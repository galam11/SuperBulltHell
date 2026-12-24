using System.Collections.Generic;
using UnityEngine;

/// <summary>What a person does when all lines were said.</summary>
public enum NpcAfterwards { StartAgain, RepeatLastLine, StaySilent }

/// <summary>
/// A person on a special floor: turns to the player who comes close and says one line after the other. Runs on real time, so the player can
/// stand still and read. Zombies ignore people.
/// </summary>
public class Npc : MonoBehaviour
{
    [Tooltip("Written before every line. Empty = only the line.")]
    [SerializeField] string personName = "";
    [Tooltip("Said one after the other while the player is close.")]
    [TextArea(1, 4)]
    [SerializeField] List<string> lines = new();
    [Tooltip("Real seconds each line stays on screen.")]
    [SerializeField, Min(0.5f)] float secondsPerLine = 4f;
    [Tooltip("How close the player has to come, in cells.")]
    [SerializeField, Min(0.5f)] float hearingDistance = 2.5f;
    [Tooltip("After the last line, when the player comes back.")]
    [SerializeField] NpcAfterwards afterwards = NpcAfterwards.RepeatLastLine;

    [Header("Looks")]
    [Tooltip("Turns to the player. The picture has to look to the right.")]
    [SerializeField] Transform art;
    [SerializeField] bool turnsToPlayer = true;
    [Tooltip("Degrees per real second.")]
    [SerializeField, Min(0f)] float turnSpeed = 360f;

    SpecialFloorRunner floor;
    int nextLine;
    float lineLeft;
    bool saidAll; // waits until the player leaves and comes back

    /// <summary>The floor started: from now on this person can speak.</summary>
    public void Begin(SpecialFloorRunner runner) => floor = runner;

    void Update()
    {
        var player = PlayerMovement.Instance;
        if (floor == null || player == null || Time.timeScale <= 0f) return;
        lineLeft -= Time.unscaledDeltaTime;
        Vector2 toPlayer = player.transform.position - transform.position;
        if (toPlayer.sqrMagnitude > hearingDistance * hearingDistance)
        {
            saidAll = false;
            return;
        }
        if (turnsToPlayer && art != null)
        {
            var target = Quaternion.Euler(0f, 0f, Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg);
            art.rotation = Quaternion.RotateTowards(art.rotation, target, turnSpeed * Time.unscaledDeltaTime);
        }
        if (lineLeft <= 0f && !saidAll) SayNext();
    }

    void SayNext()
    {
        if (nextLine >= lines.Count) return;
        string line = lines[nextLine];
        floor.Say(personName == "" ? line : $"{personName}: {line}", secondsPerLine);
        lineLeft = secondsPerLine;
        nextLine++;
        if (nextLine < lines.Count) return;
        saidAll = true;
        nextLine = afterwards switch
        {
            NpcAfterwards.StartAgain => 0,
            NpcAfterwards.RepeatLastLine => lines.Count - 1,
            _ => lines.Count,
        };
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, hearingDistance);
    }
}
