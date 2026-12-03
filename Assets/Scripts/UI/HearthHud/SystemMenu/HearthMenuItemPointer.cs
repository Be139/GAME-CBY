using UnityEngine;
using UnityEngine.EventSystems;

// Added at runtime by HearthSystemMenuView to each row label and value text: hover selects,
// click confirms (or, on a setting value, steps down on the left half and up on the right half).
[DisallowMultipleComponent]
public sealed class HearthMenuItemPointer : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    private HearthSystemMenuView view;
    private int index;
    private bool isValue;

    public void Bind(HearthSystemMenuView owner, int rowIndex, bool valueText)
    {
        view = owner;
        index = rowIndex;
        isValue = valueText;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (view != null)
        {
            view.PointerEntered(index);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (view == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        bool rightHalf = true;
        RectTransform rect = transform as RectTransform;
        Vector2 local;
        if (rect != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out local))
        {
            rightHalf = local.x >= rect.rect.center.x;
        }

        view.PointerClicked(index, isValue, rightHalf);
    }
}
