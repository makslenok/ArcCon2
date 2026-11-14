using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Показывает анимированное вступление новой игры и плавно возвращает интерфейс истории.
/// </summary>
public partial class ScriptReader
{
    private AnimatedChapterIntro _animatedIntro;

    private IEnumerator MainMenuIntroSequenceCoroutine(float startupHold)
    {
        SetBackgroundTransitionRunning(true);
        _isIntroSequenceRunning = true;
        StoryRuntimeFlags.MarkChapterIntroShown();
        SetGameplayUiVisibleForIntro(false);

        // The scene already has a black transition cover; keep the initial wait brief.
        float hold = Mathf.Clamp(startupHold, 0f, 0.35f);
        if (hold > 0f) yield return new WaitForSecondsRealtime(hold);

        EnsureBackgroundFadeOverlay();
        Transform parent = backgroundFadeOverlay != null ? backgroundFadeOverlay.transform.parent : null;
        if (parent == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            parent = canvas != null ? canvas.transform : null;
        }

        if (parent != null)
        {
            _animatedIntro = AnimatedChapterIntro.Create(parent, dialogueBox != null ? dialogueBox.font : null);
            EnsureBackgroundFadeOverlay();
            yield return null;
            _animatedIntro.ApplyLayout();
            yield return FadeOverlayTo(0f, GetEffectiveFadeDuration(backgroundFadeInDuration, 0.3f));
            _animatedIntro.Begin();
            SetBackgroundTransitionRunning(false);

            while (_animatedIntro != null && !_animatedIntro.IsComplete)
            {
                yield return null;
            }
        }

        yield return FinishIntroAndStartGameCoroutine();
    }

    private IEnumerator FinishIntroAndStartGameCoroutine()
    {
        SetBackgroundTransitionRunning(true);
        yield return FadeOverlayTo(1f, GetEffectiveFadeDuration(introExitFadeOutDuration, 0.3f));
        DisposeAnimatedIntro();

        // Restore story visuals under black before revealing the first line.
        SetGameplayUiVisibleForIntro(true);
        yield return null;
        yield return FadeOverlayTo(0f, GetEffectiveFadeDuration(backgroundFadeInDuration, 0.3f));
        _isIntroSequenceRunning = false;
        _readingOverlayClosedFrame = Time.frameCount;
        ResetAutoAdvanceDelay();
        SetBackgroundTransitionRunning(false);
    }

    private void DisposeAnimatedIntro()
    {
        if (_animatedIntro != null) _animatedIntro.Dispose();
        _animatedIntro = null;
    }

    private void DestroyLegacyIntroObjects()
    {
        Texture introTexture = null;
        if (introVideoRoot != null)
        {
            RawImage rawImage = introVideoRoot.GetComponent<RawImage>();
            if (rawImage != null)
            {
                introTexture = rawImage.texture;
                rawImage.texture = null;
            }

            VideoPlayer player = introVideoRoot.GetComponent<VideoPlayer>();
            if (player != null)
            {
                player.Stop();
                player.clip = null;
                player.targetTexture = null;
            }
        }

        if (backgroundVideoImage != null && introTexture != null && backgroundVideoImage.texture == introTexture)
        {
            backgroundVideoImage.texture = null;
            backgroundVideoImage.gameObject.SetActive(false);
        }

        if (introSecondTapOverlay != null &&
            (introVideoRoot == null || !introSecondTapOverlay.transform.IsChildOf(introVideoRoot.transform)))
        {
            introSecondTapOverlay.SetActive(false);
            Destroy(introSecondTapOverlay);
        }
        if (introVideoRoot != null)
        {
            introVideoRoot.SetActive(false);
            Destroy(introVideoRoot);
        }
        introVideoRoot = null;
        introSecondTapOverlay = null;
    }
}
