using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(PlayerStats))]
public class PlayerRespawn : MonoBehaviour
{
    public float baseRespawnTime = 8f;
    public float respawnTimePerLevel = 1.5f;

    private PlayerStats stats;
    private NavMeshAgent agent;
    private PlayerController controller;
    private SkillController skillController;

    // 기지가 아직 없어 시작 위치를 기지로 사용
    private Vector3 spawnPos;
    private Quaternion spawnRot;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<PlayerController>();
        skillController = GetComponent<SkillController>();

        spawnPos = transform.position;
        spawnRot = transform.rotation;

        stats.OnDeath += HandleDeath;
    }

    void OnDestroy()
    {
        if (stats != null) stats.OnDeath -= HandleDeath;
    }

    void HandleDeath()
    {
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        SetAlive(false);
        yield return new WaitForSeconds(baseRespawnTime + respawnTimePerLevel * stats.level);

        SetAlive(true);
        if (agent != null) agent.Warp(spawnPos);
        transform.rotation = spawnRot;
        stats.Revive();
    }

    void SetAlive(bool alive)
    {
        if (!alive && agent != null) agent.ResetPath();

        if (controller != null) controller.enabled = alive;
        if (skillController != null) skillController.enabled = alive;
        if (agent != null) agent.enabled = alive;

        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = alive;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = alive;
    }
}
