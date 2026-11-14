using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Анимирует экран загрузки с вращением карт Таро и опциональным музыкальным сопровождением.
/// </summary>
public class TarotLoadingSpinner : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject root;
    [SerializeField] private RectTransform[] cards;
    [SerializeField] private float radius = 170f;
    [SerializeField] private float orbitSpeedDegPerSec = 45f;
    [SerializeField] private float cardTiltDeg = 0f;
    [SerializeField] private bool faceOutward = true;

    [Header("Pulse")]
    [SerializeField] private bool usePulse = true;
    [SerializeField] private float pulseAmplitude = 0.08f;
    [SerializeField] private float pulseSpeed = 1.6f;
    [SerializeField] private float baseScale = 1f;

    [Header("Audio")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private bool loopMusic = true;

    [Header("State")]
    [SerializeField] private bool startOnAwake;

    private bool _running;
    private float _angle;

    private void Awake()
    {
        if (root == null)
        {
            root = gameObject;
        }

        if (!startOnAwake)
        {
            root.SetActive(false);
        }
    }

    private void Start()
    {
        if (startOnAwake)
        {
            StartLoading();
        }
    }

    private void Update()
    {
        if (!_running || cards == null || cards.Length == 0)
        {
            return;
        }

        float dt = Time.unscaledDeltaTime;
        _angle += orbitSpeedDegPerSec * dt;
        if (_angle >= 360f)
        {
            _angle -= 360f;
        }

        int count = cards.Length;
        float step = 360f / count;

        for (int i = 0; i < count; i++)
        {
            RectTransform card = cards[i];
            if (card == null)
            {
                continue;
            }

            float a = (_angle + (step * i)) * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            card.anchoredPosition = pos;

            float visualAngle = Mathf.Atan2(pos.y, pos.x) * Mathf.Rad2Deg;
            float z = faceOutward ? visualAngle - 90f : visualAngle + 90f;
            card.localRotation = Quaternion.Euler(0f, 0f, z + cardTiltDeg);

            float scale = baseScale;
            if (usePulse)
            {
                scale += Mathf.Sin((Time.unscaledTime * pulseSpeed) + i) * pulseAmplitude;
            }
            card.localScale = Vector3.one * Mathf.Max(0.01f, scale);
        }
    }

    public void StartLoading()
    {
        _running = true;
        if (root != null)
        {
            root.SetActive(true);
        }

        TryStartMusic();
    }

    public void StopLoading()
    {
        _running = false;
        if (root != null)
        {
            root.SetActive(false);
        }

        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    public void ToggleLoading()
    {
        if (_running)
        {
            StopLoading();
        }
        else
        {
            StartLoading();
        }
    }

    private void TryStartMusic()
    {
        if (musicSource == null || musicClip == null)
        {
            return;
        }

        musicSource.clip = musicClip;
        musicSource.loop = loopMusic;
        ResponsiveSettingsMenuLayout.RegisterMusicSource(musicSource);
        musicSource.volume = Mathf.Clamp01(ResponsiveSettingsMenuLayout.GetMusicVolume());
        musicSource.Play();
    }
}
