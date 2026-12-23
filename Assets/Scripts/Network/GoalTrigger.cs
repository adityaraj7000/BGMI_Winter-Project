using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    public PlayerSide scorer;
    public MatchManager match;
    public Rigidbody ball;

    private Collider area;

    private void Awake()
    {
        area = GetComponent<Collider>();
        scorer = transform.position.x < 0 ? PlayerSide.Player2 : PlayerSide.Player1;
        match = FindFirstObjectByType<MatchManager>();
        ball = GameObject.Find("Ball").GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (!area.bounds.Contains(ball.position)) return;

        
        match.ScoreGoal(scorer);
    }
}