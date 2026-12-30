using UnityEngine;

public class TeamGoal : MonoBehaviour
{
    public int scoringTeam; // 0 = A, 1 = B
    public Rigidbody ball;

    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody == ball) LobbyManager.Instance.ScoreGoal(scoringTeam);
    }
}
