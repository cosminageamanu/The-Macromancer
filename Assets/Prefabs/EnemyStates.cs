using System.Collections.Generic;
using UnityEngine;

public class EnemyIdleState : IEnemyState {
    private Vector2 wanderDir;
    private float changeDirTimer;
    private float scanCooldown;
    private static readonly Vector2[] cardinalDirs = {
        Vector2.up, Vector2.down, Vector2.left, Vector2.right
    };
    public void EnterState(Enemy enemy) {
        scanCooldown = 0.5f; // grace period before the enemy can detect the player again
        PickOpenDirection(enemy);
    }

    private void PickOpenDirection(Enemy enemy, Vector2 excludeDir = default) {
        List <Vector2> openDirs= new List<Vector2>();
        List<Vector2> preferredDirs = new List<Vector2>();

        foreach(Vector2 dir in cardinalDirs) {
            if (!Physics2D.Raycast(enemy.transform.position, dir, 0.75f, enemy.wallLayer)) {
                openDirs.Add(dir);
                if (dir != excludeDir) {
                    preferredDirs.Add(dir);
                }
            }
        }

        if (preferredDirs.Count > 0) {
            wanderDir = preferredDirs[Random.Range(0, preferredDirs.Count)];
        } else if (openDirs.Count > 0) {
            wanderDir = openDirs[Random.Range(0, openDirs.Count)];
        }
        else wanderDir = cardinalDirs[Random.Range(0, cardinalDirs.Length)]; // if all directions are blocked, pick a random direction

        changeDirTimer = Random.Range(1.2f, 2.5f);
    }

    public void UpdateState(Enemy enemy) {
        if (GameManager.instance == null || GameManager.instance.isGameOver || enemy.target == null) return;

        if (scanCooldown > 0f) {
            scanCooldown -= Time.deltaTime;
        }

        Vector2 toPlayer = enemy.target.position - enemy.transform.position;
        bool playerInRange = toPlayer.magnitude <= enemy.wakeUpDistance;

        // 1. Check if player is aligned on X or Y within wakeUpDistance
        if (scanCooldown <= 0f && playerInRange) {
            Vector2 dirToCheck = Vector2.zero;

            if (Mathf.Abs(toPlayer.x) <= enemy.axisTolerance) {
                dirToCheck = (toPlayer.y > 0) ? Vector2.up : Vector2.down;
            } else if (Mathf.Abs(toPlayer.y) <= enemy.axisTolerance) {
                dirToCheck = (toPlayer.x > 0) ? Vector2.right : Vector2.left;
            }

            if (dirToCheck != Vector2.zero) {
            // Verify clear line of sight (no wall between enemy and player)
                RaycastHit2D wallHit = Physics2D.Raycast(enemy.transform.position, dirToCheck, toPlayer.magnitude, enemy.wallLayer);
                if (wallHit.collider == null) {
                    enemy.chargeDirection = dirToCheck;
                    enemy.SwitchState(enemy.chargeState);
                    return;
                }
            }
        }

        // 2. If the player is nearby, actively sidestep to line up a charge
        if (playerInRange) {
            Vector2 horizontalDir = (toPlayer.x >= 0f) ? Vector2.right : Vector2.left;
            Vector2 verticalDir = (toPlayer.y >= 0f) ? Vector2.up : Vector2.down;

            // Prioritize closing the shorter axis gap first so it lines up quickly
            Vector2 primaryDir = (Mathf.Abs(toPlayer.x) < Mathf.Abs(toPlayer.y)) ? horizontalDir : verticalDir;
            Vector2 secondaryDir = (primaryDir == horizontalDir) ? verticalDir : horizontalDir;

            if (!Physics2D.Raycast(enemy.transform.position, primaryDir, 0.75f, enemy.wallLayer)) {
                wanderDir = primaryDir;
                changeDirTimer = 0.2f;
                return;
            } else if (!Physics2D.Raycast(enemy.transform.position, secondaryDir, 0.75f, enemy.wallLayer)) {
                wanderDir = secondaryDir;
                changeDirTimer = 0.2f;
                return;
            }
        }

        // 3. Otherwise keep patrolling, smoothly turning away from walls
        changeDirTimer -= Time.deltaTime;
        bool wallAhead = Physics2D.Raycast(enemy.transform.position, wanderDir, 0.75f, enemy.wallLayer);
        if (changeDirTimer <= 0f || wallAhead) {
            PickOpenDirection(enemy, wanderDir);
        }
    }

    public void FixedUpdateState(Enemy enemy) { 
        enemy.rb.linearVelocity = wanderDir * enemy.wanderSpeed;
    }

    public void ExitState(Enemy enemy) {
        enemy.rb.linearVelocity = Vector2.zero; // stop moving when exiting the idle state
    }
}


public class EnemyChaseState : IEnemyState {
    public void EnterState(Enemy enemy) {
        // trigger an alert animation
    }

    public void UpdateState(Enemy enemy) {
        if (GameManager.instance == null || GameManager.instance.isGameOver) return;

        float distanceToPlayer = Vector2.Distance(enemy.transform.position, enemy.target.position);

        if (distanceToPlayer <= enemy.attackDistance) {
            enemy.SwitchState(enemy.attackState);
        } else if (distanceToPlayer > enemy.wakeUpDistance * 1.5f) // lose interest if the player runs far away
          {
            enemy.SwitchState(enemy.idleState);
        } else {
            // pathfinding logic
            enemy.pathUpdateTimer -= Time.deltaTime;
            if (enemy.pathUpdateTimer <= 0f) {
                Pathfinder brain = GameObject.FindAnyObjectByType<Pathfinder>();
                enemy.currentPath = brain.FindPath(enemy.transform.position, enemy.target.position);
                enemy.currentWaypointIndex = 0;
                enemy.pathUpdateTimer = 0.2f;
            }
        }
    }

    public void FixedUpdateState(Enemy enemy) {
        if (enemy.currentPath == null || enemy.currentPath.Count == 0 || enemy.currentWaypointIndex >= enemy.currentPath.Count) {
            enemy.rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 nextWaypoint = enemy.currentPath[enemy.currentWaypointIndex];
        Vector2 direction = (nextWaypoint - (Vector2)enemy.transform.position).normalized;
        enemy.rb.linearVelocity = direction * enemy.speed;

        float distanceToWaypoint = Vector2.Distance(enemy.transform.position, nextWaypoint);
        if (distanceToWaypoint < 0.1f) {
            enemy.currentWaypointIndex++;
        }
    }

    public void ExitState(Enemy enemy) {
        enemy.rb.linearVelocity = Vector2.zero; // stop moving when exiting the chase
    }
}

public class EnemyAttackState : IEnemyState {
    public void EnterState(Enemy enemy) {
        // stop moving
        enemy.rb.linearVelocity = Vector2.zero;
    }

    public void UpdateState(Enemy enemy) {
        if (GameManager.instance == null || GameManager.instance.isGameOver) return;

        float distanceToPlayer = Vector2.Distance(enemy.transform.position, enemy.target.position);

        if (distanceToPlayer > enemy.attackDistance) {
            enemy.SwitchState(enemy.chaseState);
        } else {
            // if the player is still in range, check if our cooldown timer is finished
            if (Time.time >= enemy.nextAttackTime) {
                enemy.OnAttack(); // trigger the attack function
                enemy.nextAttackTime = Time.time + enemy.attackCooldown; // reset the timer
            }
        }
    }

    public void FixedUpdateState(Enemy enemy) {
        // force the enemy to stand completely still while in the Attack state
        enemy.rb.linearVelocity = Vector2.zero;
    }

    public void ExitState(Enemy enemy) {
        // the Chase state will handle movement when it takes over
    }
}

public class EnemyStunState : IEnemyState {
    private float stunTimer;

    public void EnterState(Enemy enemy) {
        stunTimer = 0.3f;
    }

    public void UpdateState(Enemy enemy) {
        stunTimer -= Time.deltaTime;

        if (stunTimer <= 0) {
            enemy.SwitchState(enemy.idleState);
        }
    }

    public void FixedUpdateState(Enemy enemy) {
        // we let the physics engine handle the knockback slide here
    }

    public void ExitState(Enemy enemy) {
        // stop the knockback slide when the stun ends
        enemy.rb.linearVelocity = Vector2.zero;
    }
}

public class EnemyChargeState : IEnemyState {
    private enum Phase { Windup, Charging, Recovery }
    private Phase phase;
    private float timer;

    public void EnterState(Enemy enemy) {
        phase = Phase.Windup;
        timer = 0.35f; // allows the player to dash out of the lane
        enemy.rb.linearVelocity = Vector2.zero; // stop moving during windup
        enemy.SetTint(new Color(1f, 0.5f, 0.2f));
    }

    public void UpdateState(Enemy enemy) {
        if (GameManager.instance == null || GameManager.instance.isGameOver) {
            enemy.SwitchState(enemy.idleState);
            return;
        }

        timer -= Time.deltaTime;
        
        switch (phase) {
            case Phase.Windup:
                if (timer <= 0f) {
                    phase = Phase.Charging;
                    timer = 2.0f; // charge duration
                    enemy.ResetTint();
                }
                break;
            case Phase.Charging:
                if (timer <= 0f) {
                    StartRecovery(enemy);
                }
                break;
            case Phase.Recovery:
                if (timer <= 0f) {
                    enemy.SwitchState(enemy.idleState);
                }
                break;
        }
    }

    public void FixedUpdateState(Enemy enemy) {
        if (phase == Phase.Charging) {
            enemy.rb.linearVelocity = enemy.chargeDirection * enemy.chargeSpeed;
        } else {
            enemy.rb.linearVelocity = Vector2.zero; // stop moving during windup and recovery
        }
    }

    public void OnHitObstacle(Enemy enemy) {
        if (phase == Phase.Charging) {
            StartRecovery(enemy);
        }
    }

    private void StartRecovery(Enemy enemy) {
        phase = Phase.Recovery;
        timer = 0.6f; // recovery duration
        enemy.rb.linearVelocity = Vector2.zero;
        enemy.SetTint(Color.gray);
    }

    public void ExitState(Enemy enemy) {
        enemy.rb.linearVelocity = Vector2.zero; // stop moving when exiting the charge state
        enemy.ResetTint();
    }
}