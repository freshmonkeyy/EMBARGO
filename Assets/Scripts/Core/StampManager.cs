
using UnityEngine;

public class StampManager : MonoBehaviour
{
    [Header("Current Passport Decision")]
    [SerializeField]
    private StampTarget currentPassport;

    [SerializeField]
    private StampDecision currentDecision =
        StampDecision.None;

    public StampTarget CurrentPassport =>
        currentPassport;

    public StampDecision CurrentDecision =>
        currentDecision;

    public bool HasDecision =>
        currentDecision != StampDecision.None;

    public void RegisterStamp(StampTarget target)
    {
        if (target == null)
            return;

        if (target.Decision == StampDecision.None)
            return;

        currentPassport = target;
        currentDecision = target.Decision;

        Debug.Log(
            "StampManager: " +
            currentDecision +
            " registered.",
            this
        );
    }

    public void ClearCurrentDecision()
    {
        currentPassport = null;
        currentDecision = StampDecision.None;
    }
}