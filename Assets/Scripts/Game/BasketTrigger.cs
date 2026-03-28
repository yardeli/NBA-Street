using UnityEngine;

/// <summary>
/// Attach to ScoreTrigger_Top and ScoreTrigger_Bottom GameObjects on each hoop.
/// Detects when the ball passes through for scoring validation.
/// </summary>
public class BasketTrigger : MonoBehaviour
{
    [Tooltip("Must match the tag: ScoreTriggerTop or ScoreTriggerBottom")]
    public string triggerType;

    private ScoringManager _scoringManager;
    private Transform _basketRoot;

    void Start()
    {
        _scoringManager = FindAnyObjectByType<ScoringManager>();
        // The basket root is the parent of this trigger
        _basketRoot = transform.parent;
    }

    void OnTriggerEnter(Collider other)
    {
        BallController ball = other.GetComponent<BallController>();
        if (ball == null) ball = other.GetComponentInParent<BallController>();
        if (ball == null) return;

        // Only count when ball is loose or in-flight (not held)
        if (ball.State == BallController.BallState.Held) return;

        // Ball must be moving downward to count (prevents counting upward passes through)
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic && rb.linearVelocity.y > 1f)
            return; // moving upward too fast — skip

        if (_scoringManager != null)
            _scoringManager.OnBallEnteredTrigger(triggerType, _basketRoot, ball);
    }
}
