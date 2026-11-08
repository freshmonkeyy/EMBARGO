
using UnityEngine;
using UnityEngine.EventSystems;

public class ViewSwitchBar : MonoBehaviour, IPointerClickHandler
{
    public InspectionViewSwitcher switcher;
    public bool goToCargo;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (switcher == null)
            return;

        if (goToCargo)
            switcher.ShowCargo();
        else
            switcher.ShowBooth();
    }
}
