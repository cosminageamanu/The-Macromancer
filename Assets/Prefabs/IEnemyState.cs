using UnityEngine;

public interface IEnemyState {
    // called once the moment the enemy switches into this state
    void EnterState(Enemy enemy);

    // runs every frame (replaces the Enemy's normal Update)
    void UpdateState(Enemy enemy);

    // runs on physics ticks (replaces the Enemy's normal FixedUpdate)
    void FixedUpdateState(Enemy enemy);

    // called right before switching to a new state
    void ExitState(Enemy enemy);
}
