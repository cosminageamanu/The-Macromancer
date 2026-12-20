using System.Collections.Generic;
using UnityEngine;

public class EnemyIdleState : IEnemyState
{
    private const float WallCheckDistance = 0.75f;

    private Vector2 wanderDir;
    private float changeDirTimer;
    private float scanCooldown;
    private readonly List<Vector2> openDirs = new(4);
    private readonly List<Vector2> preferredDirs = new(4);

    private static readonly Vector2[] cardinalDirs = {
        Vector2.up, Vector2.down, Vector2.left, Vector2.right
    };

    public void EnterState(Enemy enemy)
    {
        scanCooldown = 0.5f; // Grace period before the enemy can detect the player again
        PickOpenDirection(enemy);
    }

    // Picks a cardinal direction that isn't blocked by a wall (reuses lists to avoid GC allocations)
    private void PickOpenDirection(Enemy enemy, Vector2 excludeDir = default)
    {
        openDirs.Clear();
        preferredDirs.Clear();

        foreach (Vector2 dir in cardinalDirs)
        {
            if (!Physics2D.Raycast(enemy.transform.position, dir, WallCheckDistance, enemy.wallLayer))
            {
                openDirs.Add(dir);
                if (dir != excludeDir)
                {
                    preferredDirs.Add(dir);
                }
            }
        }

        if (preferredDirs.Count > 0)
        {
            wanderDir = preferredDirs[Random.Range(0, preferredDirs.Count)];
        }
        else if (openDirs.Count > 0)
        {
            wanderDir = openDirs[Random.Range(0, openDirs.Count)];
        }
        else
        {
            wanderDir = cardinalDirs[Random.Range(0, cardinalDirs.Length)];
        }

        changeDirTimer = Random.Range(1.2f, 2.5f);
    }

    public void UpdateState(Enemy enemy)
    {
        if (GameManager.instance == null || GameManager.instance.isGameOver || enemy.target == null) return;

        if (scanCooldown > 0f)
        {
            scanCooldown -= Time.deltaTime;
        }

        Vector2 toPlayer = enemy.target.position - enemy.transform.position;
        float distToPlayer = toPlayer.magnitude;
        bool playerInRange = distToPlayer <= enemy.wakeUpDistance;

        // 1. Close-range personal-space swipe so the player can't freely hug the enemy
        if (distToPlayer <= enemy.attackDistance && Time.time >= enemy.nextAttackTime)
        {
            enemy.UpdateFacing(toPlayer);
            enemy.OnAttack();
            enemy.nextAttackTime = Time.time + enemy.attackCooldown;
        }

        // 2. Check if player is aligned on X or Y within wakeUpDistance
        if (scanCooldown <= 0f && playerInRange)
        {
            Vector2 dirToCheck = Vector2.zero;

            if (Mathf.Abs(toPlayer.x) <= enemy.axisTolerance)
            {
                dirToCheck = (toPlayer.y > 0f) ? Vector2.up : Vector2.down;
            }
            else if (Mathf.Abs(toPlayer.y) <= enemy.axisTolerance)
            {
                dirToCheck = (toPlayer.x > 0f) ? Vector2.right : Vector2.left;
            }

            if (dirToCheck != Vector2.zero)
            {
                // Verify clear line of sight (no wall between enemy and player)
                RaycastHit2D wallHit = Physics2D.Raycast(enemy.transform.position, dirToCheck, distToPlayer, enemy.wallLayer);
                if (wallHit.collider == null)
                {
                    enemy.chargeDirection = dirToCheck;
                    enemy.SwitchState(enemy.chargeState);
                    return;
                }
            }
        }

        // 3. If the player is nearby but off-axis, actively sidestep to line up a charge
        if (playerInRange)
        {
            Vector2 horizontalDir = (toPlayer.x >= 0f) ? Vector2.right : Vector2.left;
            Vector2 verticalDir = (toPlayer.y >= 0f) ? Vector2.up : Vector2.down;

            // Prioritize closing the shorter axis gap first so it lines up quickly
            Vector2 primaryDir = (Mathf.Abs(toPlayer.x) < Mathf.Abs(toPlayer.y)) ? horizontalDir : verticalDir;
            Vector2 secondaryDir = (primaryDir == horizontalDir) ? verticalDir : horizontalDir;

            if (!Physics2D.Raycast(enemy.transform.position, primaryDir, WallCheckDistance, enemy.wallLayer))
            {
                wanderDir = primaryDir;
                changeDirTimer = 0.2f;
                enemy.UpdateFacing(wanderDir);
                return;
            }
            else if (!Physics2D.Raycast(enemy.transform.position, secondaryDir, WallCheckDistance, enemy.wallLayer))
            {
                wanderDir = secondaryDir;
                changeDirTimer = 0.2f;
                enemy.UpdateFacing(wanderDir);
                return;
            }
        }

        // 4. Otherwise keep patrolling, smoothly turning away from walls
        changeDirTimer -= Time.deltaTime;
        bool wallAhead = Physics2D.Raycast(enemy.transform.position, wanderDir, WallCheckDistance, enemy.wallLayer);
        if (changeDirTimer <= 0f || wallAhead)
        {
            PickOpenDirection(enemy, wanderDir);
        }

        enemy.UpdateFacing(wanderDir);
    }

    public void FixedUpdateState(Enemy enemy)
    {
        enemy.rb.linearVelocity = wanderDir * enemy.wanderSpeed;
    }

    public void ExitState(Enemy enemy)
    {
        enemy.rb.linearVelocity = Vector2.zero;
    }
}

public class EnemyChaseState : IEnemyState
{
    public void EnterState(Enemy enemy)
    {
        // Trigger an alert animation if needed
    }

    public void UpdateState(Enemy enemy)
    {
        if (GameManager.instance == null || GameManager.instance.isGameOver || enemy.target == null) return;

        float distanceToPlayer = Vector2.Distance(enemy.transform.position, enemy.target.position);

        if (distanceToPlayer <= enemy.attackDistance)
        {
            enemy.SwitchState(enemy.attackState);
        }
        else if (distanceToPlayer > enemy.wakeUpDistance * 1.5f)
        {
            enemy.SwitchState(enemy.idleState);
        }
        else
        {
            enemy.pathUpdateTimer -= Time.deltaTime;
            if (enemy.pathUpdateTimer <= 0f && enemy.pathfinder != null)
            {
                enemy.currentPath = enemy.pathfinder.FindPath(enemy.transform.position, enemy.target.position);
                enemy.currentWaypointIndex = 0;
                enemy.pathUpdateTimer = 0.2f;
            }
        }
    }

    public void FixedUpdateState(Enemy enemy)
    {
        if (enemy.currentPath == null || enemy.currentPath.Count == 0 || enemy.currentWaypointIndex >= enemy.currentPath.Count)
        {
            enemy.rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 nextWaypoint = enemy.currentPath[enemy.currentWaypointIndex];
        Vector2 direction = (nextWaypoint - (Vector2)enemy.transform.position).normalized;
        enemy.rb.linearVelocity = direction * enemy.speed;
        enemy.UpdateFacing(direction);

        float distanceToWaypoint = Vector2.Distance(enemy.transform.position, nextWaypoint);
        if (distanceToWaypoint < 0.1f)
        {
            enemy.currentWaypointIndex++;
        }
    }

    public void ExitState(Enemy enemy)
    {
        enemy.rb.linearVelocity = Vector2.zero;
    }
}

public class EnemyAttackState : IEnemyState
{
    public void EnterState(Enemy enemy)
    {
        enemy.rb.linearVelocity = Vector2.zero;
    }

    public void UpdateState(Enemy enemy)
    {
        if (GameManager.instance == null || GameManager.instance.isGameOver || enemy.target == null) return;

        float distanceToPlayer = Vector2.Distance(enemy.transform.position, enemy.target.position);

        if (distanceToPlayer > enemy.attackDistance)
        {
            enemy.SwitchState(enemy.chaseState);
        }
        else if (Time.time >= enemy.nextAttackTime)
        {
            enemy.OnAttack();
            enemy.nextAttackTime = Time.time + enemy.attackCooldown;
        }
    }

    public void FixedUpdateState(Enemy enemy)
    {
        enemy.rb.linearVelocity = Vector2.zero;
    }

    public void ExitState(Enemy enemy) { }
}

public class EnemyStunState : IEnemyState
{
    private float stunTimer;

    public void EnterState(Enemy enemy)
    {
        stunTimer = 0.3f;
    }

    public void UpdateState(Enemy enemy)
    {
        stunTimer -= Time.deltaTime;

        if (stunTimer <= 0f)
        {
            enemy.SwitchState(enemy.idleState);
        }
    }

    public void FixedUpdateState(Enemy enemy)
    {
        // Physics engine handles knockback slide via Rigidbody2D linear damping
    }

    public void ExitState(Enemy enemy)
    {
        enemy.rb.linearVelocity = Vector2.zero;
    }
}

public class EnemyChargeState : IEnemyState
{
    private enum Phase { Windup, Charging, Recovery }
    private Phase phase;
    private float timer;
    private bool wallDazed;

    public bool IsActivelyCharging => phase == Phase.Charging;
    public bool IsWallDazed => phase == Phase.Recovery && wallDazed;

    public void EnterState(Enemy enemy)
    {
        phase = Phase.Windup;
        wallDazed = false;
        timer = enemy.windupDuration;

        enemy.rb.linearVelocity = Vector2.zero;
        enemy.UpdateFacing(enemy.chargeDirection);
        enemy.SetTint(new Color(1f, 0.5f, 0.15f)); // Bright orange warning
        enemy.ShowTelegraphLine(enemy.chargeDirection, enemy.wakeUpDistance + 2f);
    }

    public void UpdateState(Enemy enemy)
    {
        if (GameManager.instance == null || GameManager.instance.isGameOver)
        {
            enemy.SwitchState(enemy.idleState);
            return;
        }

        timer -= Time.deltaTime;

        switch (phase)
        {
            case Phase.Windup:
                // Coiled-spring squash + rattle telegraph (telegraph line was already drawn in EnterState)
                float progress = 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, enemy.windupDuration));
                enemy.SetVisualSquash(1f + 0.22f * progress, 1f - 0.22f * progress);
                enemy.SetVisualJitter(0.04f * progress);

                if (timer <= 0f)
                {
                    StartCharging(enemy);
                }
                break;

            case Phase.Charging:
                if (timer <= 0f)
                {
                    StartRecovery(enemy, hitWall: false);
                }
                break;

            case Phase.Recovery:
                if (wallDazed)
                {
                    // Subtle dazed wobble so the player clearly sees the 1.5x crit window
                    float wobble = Mathf.Sin(Time.time * 28f) * 0.08f;
                    enemy.SetVisualSquash(1f + wobble, 1f - wobble);
                }

                if (timer <= 0f)
                {
                    enemy.SwitchState(enemy.idleState);
                }
                break;
        }
    }

    public void FixedUpdateState(Enemy enemy)
    {
        if (phase == Phase.Charging)
        {
            enemy.rb.linearVelocity = enemy.chargeDirection * enemy.chargeSpeed;
        }
        else if (phase == Phase.Windup)
        {
            enemy.rb.linearVelocity = Vector2.zero;
        }
        // During Recovery, wall-bounce impulse decays naturally via Rigidbody2D linear damping
    }

    private void StartCharging(Enemy enemy)
    {
        phase = Phase.Charging;
        timer = 2.0f;
        enemy.HideTelegraphLine();
        enemy.ResetVisualTransform();
        enemy.ResetTint();

        // Stretch along the charge axis for a snappy lunge silhouette
        bool horizontal = Mathf.Abs(enemy.chargeDirection.x) > 0.5f;
        enemy.SetVisualSquash(horizontal ? 1.25f : 0.82f, horizontal ? 0.82f : 1.25f);
    }

    public void OnHitObstacle(Enemy enemy, bool hitWall)
    {
        if (phase == Phase.Charging)
        {
            StartRecovery(enemy, hitWall);
        }
    }

    private void StartRecovery(Enemy enemy, bool hitWall)
    {
        phase = Phase.Recovery;
        wallDazed = hitWall;
        enemy.ResetVisualTransform();
        enemy.rb.linearVelocity = Vector2.zero;

        if (hitWall)
        {
            // Bullfighter payoff: enemy bounces off the wall, stays dazed longer, and takes 1.5x damage
            timer = enemy.wallDazedDuration;
            enemy.SetTint(new Color(0.6f, 0.6f, 0.75f)); // Dazed cool-gray tint
            enemy.rb.AddForce(-enemy.chargeDirection * enemy.wallBounceForce, ForceMode2D.Impulse);
        }
        else
        {
            timer = enemy.normalRecoveryDuration;
            enemy.SetTint(Color.gray);
        }
    }

    public void ExitState(Enemy enemy)
    {
        wallDazed = false;
        enemy.HideTelegraphLine();
        enemy.ResetVisualTransform();
        enemy.rb.linearVelocity = Vector2.zero;
        enemy.ResetTint();
    }
}