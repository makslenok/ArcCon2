using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Обрабатывает нажатие отдельной цифровой кнопки в новой мини-игре телефонного пароля.
/// </summary>
public class PhonePasswordDigitButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private PhonePasswordMiniGameController controller;
    [SerializeField] private int digit;
    [SerializeField] private Image targetImage;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite pressedSprite;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (targetImage != null && pressedSprite != null)
        {
            targetImage.sprite = pressedSprite;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        RestoreNormalSprite();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreNormalSprite();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller != null)
        {
            controller.OnDigitPressed(digit);
        }
    }

    private void OnEnable()
    {
        RestoreNormalSprite();
    }

    private void RestoreNormalSprite()
    {
        if (targetImage != null && normalSprite != null)
        {
            targetImage.sprite = normalSprite;
        }
    }
}
