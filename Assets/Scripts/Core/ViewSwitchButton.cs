
using UnityEngine;
using UnityEngine.EventSystems;

public class ViewSwitchButton : MonoBehaviour, IPointerClickHandler
{
    public ViewSwitcher viewSwitcher;
    public bool goToCargo;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            viewSwitcher == null)
            return;

        if (goToCargo)
            viewSwitcher.GoToCargo();
        else
            viewSwitcher.GoToBooth();
    }
}
