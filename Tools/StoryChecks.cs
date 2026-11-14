using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ink;
using Ink.Runtime;
using Path = System.IO.Path;

/// <summary>Compiles Ink and explores every first-chapter branch without Unity or modifying save slots.</summary>
internal static class StoryChecks
{
    private sealed class Branch
    {
        public string state;
        public Dictionary<string, int> stats = new Dictionary<string, int>();
        public HashSet<string> clues = new HashSet<string>();
        public string objective;
        public int steps;
        public int transitions;
        public bool bonus;
        public Branch Clone() => new Branch
        {
            state = state, stats = new Dictionary<string, int>(stats), clues = new HashSet<string>(clues),
            objective = objective, steps = steps, transitions = transitions, bonus = bonus
        };
    }

    private static int Main(string[] args)
    {
        try
        {
            string root = args[0];
            string sourcePath = Path.Combine(root, "Assets/InkScripts/Chapter1.ink");
            var compilerErrors = new List<string>();
            Story compiled = new Compiler(File.ReadAllText(sourcePath), new Compiler.Options
            {
                sourceFilename = sourcePath,
                errorHandler = (message, type) => { if (type == ErrorType.Error) compilerErrors.Add(message); else Console.WriteLine(type + ": " + message); }
            }).Compile();
            Require(compiled != null && compilerErrors.Count == 0, string.Join("\n", compilerErrors));
            string json = compiled.ToJson();
            CheckSingleStatAward(json);
            ExploreAllBranches(json);
            VerifyOldCheckpointCompatibility(root, json);
            if (args.Contains("--compile"))
            {
                File.WriteAllText(Path.Combine(root, "Assets/InkScripts/Chapter1.json"), json);
                Console.WriteLine("Compiled Chapter1.json updated.");
            }
            Console.WriteLine("PASS: Ink compilation, all choices, bonuses, Ivan outcomes and checkpoint round-trips.");
            return 0;
        }
        catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
    }

    private static Story Bind(string json, Branch branch, List<string> launches)
    {
        var story = new Story(json);
        story.onError += (message, type) => { if (type == ErrorType.Error) throw new Exception(message); };
        story.BindExternalFunction<string>("Character", name => { });
        story.BindExternalFunction<string>("Background", name => { });
        story.BindExternalFunction<string>("Sound", name => { });
        story.BindExternalFunction<string>("StartMiniGame", name => launches.Add(name));
        story.BindExternalFunction<string, int>("AddStat", (name, delta) => branch.stats[name] = ReadStat(branch, name) + delta);
        story.BindExternalFunction<string, int>("SetStat", (name, value) => branch.stats[name] = value);
        story.BindExternalFunction<string>("GetStat", name => ReadStat(branch, name));
        story.BindExternalFunction<string>("GetProgress", id => branch.clues.Contains(id) ? 1 : 0);
        story.BindExternalFunction<string>("DiscoverClue", id => branch.clues.Add(id));
        story.BindExternalFunction<string>("SetObjective", id => branch.objective = id);
        if (branch.state != null) story.state.LoadJson(branch.state);
        return story;
    }

    private static void CheckSingleStatAward(string json)
    {
        var branch = new Branch();
        var story = Bind(json, branch, new List<string>());
        while (story.canContinue) story.Continue();
        story.ChooseChoiceIndex(0);
        while (story.canContinue) story.Continue();
        Require(ReadStat(branch, "Эмпатия") == 5, "First choice must award exactly 5 empathy.");
    }

    private static void ExploreAllBranches(string json)
    {
        var pending = new Queue<Branch>();
        pending.Enqueue(new Branch());
        int endings = 0, supported = 0, isolated = 0, bonuses = 0, snapshots = 0;
        var objectives = new HashSet<string> { "scan_notes", "meet_alice", "investigate_father", "find_album" };
        while (pending.Count > 0)
        {
            Branch branch = pending.Dequeue();
            var launches = new List<string>();
            Story story = Bind(json, branch, launches);
            bool ended = false;
            while (!ended)
            {
                Require(branch.steps++ < 500, "Story loop or deadlock detected.");
                if (story.canContinue)
                {
                    story.Continue();
                    if (launches.Count > 0)
                    {
                        if (launches.Contains("CalculatorMiniGame"))
                        {
                            // Cover both solving and leaving the optional puzzle.
                            Branch solved = branch.Clone();
                            solved.clues.Add("journal_clue_1");
                            solved.bonus = true;
                            solved.stats["Благосклонность звёзд"] = ReadStat(solved, "Благосклонность звёзд") + 5;
                            solved.state = story.state.ToJson();
                            solved.transitions++;
                            pending.Enqueue(solved);
                        }
                        branch.state = story.state.ToJson();
                        branch.transitions++;
                        launches.Clear();
                        story = Bind(json, branch, launches); // Actual stable return, never a fresh-story divert.
                        snapshots++;
                    }
                    continue;
                }
                Require(story.currentChoices.Count <= 3, "More choices than the three visible buttons support.");
                if (story.currentChoices.Count == 1 && story.currentChoices[0].text.Trim() == "Нажать кнопку")
                {
                    branch.state = story.state.ToJson();
                    story = Bind(json, branch, launches);
                    story.ChoosePathString("scene3_after_scan");
                    snapshots++;
                    continue;
                }
                if (story.currentChoices.Count == 0)
                {
                    Require(branch.objective == "find_album", "Missing final investigation objective.");
                    Require(branch.clues.Contains("tower_warning"), "Missing final clue.");
                    int trust = Convert.ToInt32(story.variablesState["ivan_trust"]);
                    Require(branch.clues.Contains("ivan_help") == (trust > 0), "Ivan support does not match trust.");
                    if (trust > 0) supported++; else isolated++;
                    if (branch.bonus) bonuses++;
                    Require(branch.transitions >= 2, "Expected password and arcana mini-game transitions.");
                    endings++;
                    ended = true;
                    continue;
                }
                Require(string.IsNullOrEmpty(branch.objective) || objectives.Contains(branch.objective), "Unknown investigation objective: " + branch.objective);
                string stateBeforeChoice = story.state.ToJson();
                for (int i = 0; i < story.currentChoices.Count; i++)
                {
                    Branch next = branch.Clone();
                    next.state = stateBeforeChoice;
                    Story nextStory = Bind(json, next, new List<string>());
                    nextStory.ChooseChoiceIndex(i);
                    next.state = nextStory.state.ToJson();
                    pending.Enqueue(next);
                }
                ended = true;
            }
        }
        Require(endings > 0 && supported > 0 && isolated > 0 && bonuses > 0, "Insufficient branch coverage.");
        Console.WriteLine($"Explored {endings} endings ({supported} with Ivan, {isolated} isolated, {bonuses} with calculator clue); {snapshots} checkpoint round-trips.");
    }

    private static void VerifyOldCheckpointCompatibility(string root, string json)
    {
        // Existing labels are contractual for legacy scene returns and saved state.
        string[] labels = { "scene1_chronos", "scene1_after_buy", "scene2_room", "after_phonegame", "scene3_first_spread", "scene3_wait_phone", "scene3_after_scan", "after_hidentaro", "scene4_library", "scene5_prep", "scene6_channel", "scene6_ivan", "scene7_final_sync" };
        foreach (string label in labels)
        {
            var branch = new Branch();
            Story story = Bind(json, branch, new List<string>());
            story.ChoosePathString(label);
            branch.state = story.state.ToJson();
            Story restored = Bind(json, branch, new List<string>());
            Require(restored.canContinue, "Legacy label unavailable: " + label);
        }
    }

    private static int ReadStat(Branch branch, string name) => branch.stats.TryGetValue(name, out int value) ? value : 0;
    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}
