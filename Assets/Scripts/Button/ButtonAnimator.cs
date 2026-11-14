using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Запускает анимацию Animator при клике по UI-кнопке.
/// </summary>
public class ButtonAnimator : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Animator _animator;
  
    // Start is called once before the first execution of Update after the MonoBehaviour is created
  
    // Update is called once per frame
    void OnDisable()
    {
       _animator.SetTrigger("Normal");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        _animator.SetTrigger("Highlighted");
    }
}
