using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Стабильные портреты, смена говорящего и затемнение во время авторского текста.</summary>
public partial class ScriptReader
{
    private string _displayedCharacterName = "None";
    private bool _isCharacterDimmed;
    private Image _outgoingCharacterImage;
    private string _outgoingCharacterName;
    private bool _outgoingCharacterMirrored;
    private Coroutine _characterVideoPrepareCoroutine;

    public string DisplayedCharacterName => _displayedCharacterName;
    public bool IsCharacterDimmed => _isCharacterDimmed;
    internal Image OutgoingCharacterImage => _outgoingCharacterImage;
    internal string OutgoingCharacterName => _outgoingCharacterName;
    internal bool OutgoingCharacterMirrored => _outgoingCharacterMirrored;

    public void ChangeCharacter(string charName)
    {
        ApplyCharacterPresentation(charName, true);
        SaveVisualState();
    }

    private void ApplyCharacterPresentation(string charName, bool animate)
    {
        string name = string.IsNullOrWhiteSpace(charName) ? "None" : charName.Trim();
        if (string.Equals(name, "Hidden", StringComparison.OrdinalIgnoreCase))
        {
            ClearCharacterPresentation();
            return;
        }

        bool narration = string.Equals(name, "None", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "NoneHero", StringComparison.OrdinalIgnoreCase);
        if (narration)
        {
            _currentCharacterName = "None";
            SetCharacterSpeakerName(null);
            if (_displayedCharacterName == "None") return;
            if (_isCharacterDimmed && animate) return;
            _isCharacterDimmed = true;
            float brightness = Mathf.Clamp(inactiveCharacterBrightness, 0.2f, 0.9f);
            TransitionCharacterColor(new Color(brightness, brightness, brightness, 1f), animate);
            return;
        }

        if (name == _displayedCharacterName)
        {
            _currentCharacterName = name;
            SetCharacterSpeakerName(name);
            bool wasDimmed = _isCharacterDimmed;
            _isCharacterDimmed = false;
            if (wasDimmed || !animate) TransitionCharacterColor(Color.white, animate);
            return;
        }

        Sprite sprite = GameResourceLoader.LoadCharacterSprite(name);
        VideoClip video = LoadCharacterVideoClip(name);
        bool useVideo = video != null && characterVideoPlayer != null && characterVideoImage != null;
        if (sprite == null && !useVideo) return;

        StopCharacterFade();
        CaptureOutgoingCharacter(animate);
        StopCharacterVideo();
        _currentCharacterName = name;
        _displayedCharacterName = name;
        _isCharacterDimmed = false;
        // A character keeps the same place across dialogue, narration and saved games.
        _useMirroredCharacterSide = alternateCharacterSide && name != "Mark" && name != "GG";
        if (character != null)
        {
            character.sprite = sprite;
            character.raycastTarget = false;
            character.gameObject.SetActive(sprite != null);
        }
        SetCharacterColor(new Color(1f, 1f, 1f, animate ? 0f : 1f));

        if (useVideo)
        {
            characterVideoImage.raycastTarget = false;
            // Keep the sprite visible until the prepared video has a usable frame.
            characterVideoPlayer.playOnAwake = false;
            characterVideoPlayer.isLooping = loopCharacterVideo;
            characterVideoPlayer.renderMode = VideoRenderMode.APIOnly;
            characterVideoPlayer.audioOutputMode = muteCharacterVideo ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
            characterVideoPlayer.clip = video;
            characterVideoPlayer.Prepare();
            _characterVideoPrepareCoroutine = StartCoroutine(ApplyPreparedCharacterVideoCoroutine(video));
        }

        _responsiveStoryLayout?.Apply();
        SetCharacterSpeakerName(name);
        TransitionCharacterColor(Color.white, animate);
    }

    private void SetCharacterSpeakerName(string name)
    {
        if (nameTag != null) nameTag.text = name == null ? string.Empty : GameLocalization.CharacterName(name);
        UpdateNameBoxVisibility(name != null);
    }

    private void TransitionCharacterColor(Color target, bool animate)
    {
        StopCharacterFade();
        if (!animate || characterFadeDuration <= 0f || !isActiveAndEnabled)
        {
            SetCharacterColor(target);
            HideOutgoingCharacter();
            return;
        }
        Color current = character != null ? character.color : characterVideoImage != null ? characterVideoImage.color : target;
        _characterFadeCoroutine = StartCoroutine(CharacterColorCoroutine(current, target));
    }

    private IEnumerator CharacterColorCoroutine(Color from, Color to)
    {
        float outgoingAlpha = _outgoingCharacterImage != null ? _outgoingCharacterImage.color.a : 0f;
        float elapsed = 0f;
        while (elapsed < characterFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / characterFadeDuration));
            SetCharacterColor(Color.Lerp(from, to, t));
            if (_outgoingCharacterImage != null)
            {
                Color outgoing = _outgoingCharacterImage.color;
                outgoing.a = outgoingAlpha * (1f - t);
                _outgoingCharacterImage.color = outgoing;
            }
            yield return null;
        }
        SetCharacterColor(to);
        HideOutgoingCharacter();
        _characterFadeCoroutine = null;
    }

    private void SetCharacterColor(Color color)
    {
        if (character != null) character.color = color;
        if (characterVideoImage != null) characterVideoImage.color = color;
        CanvasGroup nameGroup = EnsureNameBoxCanvasGroup();
        if (nameGroup != null) nameGroup.alpha = color.a;
    }

    private void StopCharacterFade()
    {
        if (_characterFadeCoroutine == null) return;
        StopCoroutine(_characterFadeCoroutine);
        _characterFadeCoroutine = null;
    }

    private void CaptureOutgoingCharacter(bool animate)
    {
        HideOutgoingCharacter();
        if (!animate || character == null || !character.gameObject.activeInHierarchy || character.sprite == null || character.color.a <= 0f)
            return;
        if (_outgoingCharacterImage == null)
        {
            GameObject outgoing = new GameObject("CharacterTransition", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            outgoing.transform.SetParent(character.transform.parent, false);
            _outgoingCharacterImage = outgoing.GetComponent<Image>();
            _outgoingCharacterImage.raycastTarget = false;
            _outgoingCharacterImage.preserveAspect = true;
        }
        RectTransform source = character.rectTransform;
        RectTransform target = _outgoingCharacterImage.rectTransform;
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.sizeDelta = source.sizeDelta;
        target.anchoredPosition = source.anchoredPosition;
        target.localScale = source.localScale;
        target.SetSiblingIndex(source.GetSiblingIndex() + 1);
        _outgoingCharacterImage.sprite = character.sprite;
        _outgoingCharacterName = _displayedCharacterName;
        _outgoingCharacterMirrored = _useMirroredCharacterSide;
        _outgoingCharacterImage.color = character.color;
        _outgoingCharacterImage.gameObject.SetActive(true);
    }

    private void HideOutgoingCharacter()
    {
        if (_outgoingCharacterImage != null) _outgoingCharacterImage.gameObject.SetActive(false);
    }

    private void ClearCharacterPresentation()
    {
        StopCharacterFade();
        StopCharacterVideo();
        HideOutgoingCharacter();
        _currentCharacterName = "None";
        _displayedCharacterName = "None";
        _isCharacterDimmed = false;
        if (character != null) character.gameObject.SetActive(false);
        SetCharacterSpeakerName(null);
    }

    private void RestoreCharacterPresentation(string speaker, string displayedCharacter, bool dimmed)
    {
        ClearCharacterPresentation();
        if (string.IsNullOrWhiteSpace(displayedCharacter) || displayedCharacter == "None") return;
        ApplyCharacterPresentation(displayedCharacter, false);
        if (dimmed || speaker == "None" || speaker == "NoneHero") ApplyCharacterPresentation("None", false);
        SaveVisualState();
    }

    private void DisposeCharacterPresentation()
    {
        StopCharacterFade();
        StopCharacterVideo();
        if (_outgoingCharacterImage != null) Destroy(_outgoingCharacterImage.gameObject);
    }
}
