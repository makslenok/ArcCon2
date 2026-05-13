using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Заменяет устаревший StandaloneInputModule на InputSystemUIInputModule для нового Input System.
/// </summary>
public class EventSystemInputModuleAutoFix : MonoBehaviour
{
    private void Awake()
    {
        ApplyFix();
    }

    private void OnEnable()
    {
        ApplyFix();
    }

    private void ApplyFix()
    {
        EventSystem eventSystem = GetComponent<EventSystem>();
        if (eventSystem == null)
        {
            return;
        }

#if ENABLE_INPUT_SYSTEM
        StandaloneInputModule oldModule = GetComponent<StandaloneInputModule>();
        if (oldModule != null)
        {
            oldModule.enabled = false;
        }

        InputSystemUIInputModule newModule = GetComponent<InputSystemUIInputModule>();
        if (newModule == null)
        {
            newModule = gameObject.AddComponent<InputSystemUIInputModule>();
        }

        newModule.enabled = true;
#else
        InputSystemUIInputModule newModule = GetComponent<InputSystemUIInputModule>();
        if (newModule != null)
        {
            newModule.enabled = false;
        }

        StandaloneInputModule oldModule = GetComponent<StandaloneInputModule>();
        if (oldModule == null)
        {
            oldModule = gameObject.AddComponent<StandaloneInputModule>();
        }

        oldModule.enabled = true;
#endif
    }
}
