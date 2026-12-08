using System;
using Echoheart.AI;
using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Echoheart.World
{
    /// <summary>
    /// Extra enemy spawners scattered over the Realms map, on top of the six the main population owns. They are
    /// placed in the scene (so they can opt out of the six-enemy cap) and only run while the game is being played
    /// outside the final boss fight, the same rule the main population follows.
    /// </summary>
    public sealed class RealmPopulation : MonoBehaviour
    {
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private EnemySpawner[] _spawners = Array.Empty<EnemySpawner>();

        private GameState _state = GameState.Title;
        private bool _insideArena;
        private bool _resetting;

        private bool Simulating => _state == GameState.Playing && !_insideArena && !_resetting;

        private void OnEnable()
        {
            GameEvents.StateChanged += HandleState;
            GameEvents.RetryRequested += HandleRetry;
            GameEvents.BossEncounterStarted += HandleArena;
        }

        private void OnDisable()
        {
            GameEvents.StateChanged -= HandleState;
            GameEvents.RetryRequested -= HandleRetry;
            GameEvents.BossEncounterStarted -= HandleArena;
            Synchronize(false);
        }

        private void Start()
        {
            // The island's spawner prefabs carry a stone and a marker post so a source reads as a place to fight.
            // On this map enemies roam everywhere, so those props just look stuck to them: hide them here only.
            // Runs after EnemyPopulationV14 (order -350) has created its six, so those are covered too.
            foreach (EnemySpawner spawner in FindObjectsByType<EnemySpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (Transform child in spawner.transform)
                    if (child.name == "Source stone" || child.name.Contains(" marker "))
                        child.gameObject.SetActive(false);

            if (_flow != null) _state = _flow.State;
            Synchronize(Simulating);
        }

        private void HandleState(GameState state)
        {
            _state = state;
            _resetting = false;
            Synchronize(Simulating);
        }

        private void HandleRetry(RetryScope scope)
        {
            _resetting = true;
            if (scope != RetryScope.BossArena) _insideArena = false;
            Synchronize(false);
        }

        // Only the final boss raises the global event: the side bosses share the map with the enemies.
        private void HandleArena()
        {
            _insideArena = true;
            Synchronize(false);
        }

        // A delayed respawn can re-enable a brain inside the spawner's Update; settle it after that tick.
        private void LateUpdate() => Synchronize(Simulating);

        private void Synchronize(bool simulate)
        {
            foreach (EnemySpawner spawner in _spawners)
            {
                if (spawner == null) continue;
                if (spawner.enabled != simulate) spawner.enabled = simulate;
                EnemyBrain enemy = spawner.Current;
                if (enemy == null) continue;
                if (!simulate && enemy.enabled)
                {
                    if (enemy.Current == EnemyBrain.State.BeingInhaled) enemy.OnInhaleCancel();
                    EnemyAttackBehaviour attack = enemy.GetComponent<EnemyAttackBehaviour>();
                    if (attack != null) attack.Cancel();
                }
                bool resuming = simulate && !enemy.enabled;
                if (enemy.enabled != simulate) enemy.enabled = simulate;
                NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    if (!simulate) agent.isStopped = true;
                    else if (resuming)
                        agent.isStopped = enemy.Current == EnemyBrain.State.Attack || enemy.Current == EnemyBrain.State.Idle;
                }
            }
        }
    }
}
