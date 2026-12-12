using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Sprite-driven technical animator replacing procedural stick silhouettes with the real
    /// sliced frames from d8f1fe-2-new_version.png and held weapons from fb1226-5-extra.png.
    /// Preserves all KineticRunner / Agent / EnforcerRagdoll hooks with zero mechanic changes.
    /// </summary>
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        public readonly Transform[] bones = new Transform[8];
        public readonly float[] lengths = { .47f, .46f, .47f, .46f, .32f, .29f, .32f, .29f };

        Transform root, spriteNode, weaponPivot;
        SpriteRenderer bodyRenderer, weaponRenderer, visorGlint;
        Rigidbody2D body;
        EscapeGame game;
        KineticRunner runner;
        Agent agent;

        public bool low, rolling, wall, airborne;

        float animClock, rollClock, wallClock, meleeClock, attackUntil, recoilKick;
        int strike, comboStep;
        bool wasRolling, wasWall, facingLeft;
        Vector2 aim = Vector2.right;

        // Visual scale calibrated to the 1.8m capsule collider (sprite height ~82px at PPU 100 -> ~2.15 scale)
        const float RunnerVisualScale = 2.18f;
        const float EnemyVisualScale = 2.45f;
        const float FeetOffsetY = -0.90f;

        public void Init(EscapeGame owner, Rigidbody2D rb, bool flipped)
        {
            game = owner;
            body = rb;
            facingLeft = flipped;
            runner = rb.GetComponent<KineticRunner>();
            agent = rb.GetComponent<Agent>();

            root = Art.Node(transform, "VisualRoot");

            // Keep dummy bone hierarchy so EnforcerRagdoll.Bind() continues working seamlessly
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = Art.Node(root, "Bone_" + i, 0, i < 4 ? -.2f : .35f);
            }

            spriteNode = Art.Node(root, "Sprite", 0, FeetOffsetY);
            float baseScale = agent ? EnemyVisualScale : RunnerVisualScale;
            spriteNode.localScale = new Vector3(flipped ? -baseScale : baseScale, baseScale, 1f);

            bodyRenderer = spriteNode.gameObject.AddComponent<SpriteRenderer>();
            bodyRenderer.color = Art.Ink;
            bodyRenderer.sortingOrder = agent ? 6 : 8;
            if (game.unlit) bodyRenderer.sharedMaterial = game.unlit;

            if (runner)
            {
                // Held weapon pivot positioned at runner chest/hand grip
                weaponPivot = Art.Node(root, "WeaponGrip", 0.14f, 0.22f);
                var wNode = Art.Node(weaponPivot, "WeaponSprite");
                wNode.localScale = new Vector3(0.56f, 0.56f, 1f);
                weaponRenderer = wNode.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = Art.Ink;
                weaponRenderer.sortingOrder = 9;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;
            }
            else if (agent && (agent.role == Role.Chaser || agent.role == Role.Interceptor))
            {
                // Subtle glowing crimson visor pinpoint in pure Limbo/Vector dark cyberpunk style
                var glint = Art.Shape(root, game.fx.art.glow, flipped ? -0.18f : 0.18f, 0.56f, 0.36f, 0.22f,
                    new Color(1f, 0.14f, 0.22f, 0.9f), 9);
                visorGlint = glint;
            }

            ApplyInitialFrame();
        }

        void ApplyInitialFrame()
        {
            var v = game ? game.sprites : null;
            if (!v || !bodyRenderer) return;

            if (agent)
            {
                if (agent.role == Role.Shield) bodyRenderer.sprite = SafeGet(v.shieldEnforcer, 0);
                else bodyRenderer.sprite = SafeGet(v.cyberInterceptor, 0);
            }
            else
            {
                bodyRenderer.sprite = SafeGet(v.runnerSprint, 0);
            }
        }

        public void Attack(Vector2 axis, int pose)
        {
            aim = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.right;
            strike = pose;
            attackUntil = Time.time + (pose == 0 ? 0.20f : 0.34f);
            if (pose == 0)
            {
                recoilKick = 1f;
            }
            else
            {
                meleeClock = 0f;
                comboStep = (comboStep + 1) % 3;
            }
        }

        public void StopPose()
        {
            // Switch knocked-out enemy to its impact/staggered silhouette frame as physics tumbles it
            var v = game ? game.sprites : null;
            if (v && bodyRenderer && agent)
            {
                if (agent.role == Role.Shield) bodyRenderer.sprite = SafeGet(v.shieldEnforcer, 2);
                else bodyRenderer.sprite = SafeGet(v.cyberInterceptor, 2);
            }
            if (visorGlint) visorGlint.enabled = false;
            enabled = false;
        }

        void Update()
        {
            if (!game || game.Paused || !bodyRenderer) return;
            var v = game.sprites;
            if (!v) return;

            float dt = Time.deltaTime;
            float vx = body ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float vy = body ? body.linearVelocity.y : 0f;

            if (agent)
            {
                UpdateEnemyAnimation(v, dt, vx, vy);
                return;
            }

            UpdateRunnerAnimation(v, dt, vx, vy);
        }

        void UpdateRunnerAnimation(KineticSpriteVault v, float dt, float vx, float vy)
        {
            bool attacking = Time.time < attackUntil;
            var move = runner ? runner.Motion : KineticRunner.Move.Sprint;

            if (rolling && !wasRolling) rollClock = 0f;
            if (wall && !wasWall) wallClock = 0f;
            wasRolling = rolling;
            wasWall = wall;

            Sprite chosen = null;
            float targetScaleX = RunnerVisualScale;
            float targetScaleY = RunnerVisualScale;
            float targetY = FeetOffsetY;
            float targetAngle = 0f;
            bool showWeapon = true;

            if (rolling || move == KineticRunner.Move.Roll)
            {
                rollClock += dt * 15f;
                int idx = Mathf.Clamp(Mathf.FloorToInt(rollClock), 0, 4);
                chosen = SafeGet(v.runnerRoll, idx);
                targetScaleX = RunnerVisualScale * 1.08f;
                targetScaleY = RunnerVisualScale * 1.08f;
                showWeapon = false;
            }
            else if (attacking && strike > 0)
            {
                // 6-Frame Fist-to-Fist Melee Combat Combo (01..06)
                meleeClock += dt * 16f;
                int idx;
                if (strike == 2 || low)
                {
                    // Low slide sweep kick
                    idx = 1;
                }
                else if (strike == 3 || airborne)
                {
                    // Airborne flying kick
                    idx = 2;
                }
                else
                {
                    // Ground melee combo cycling cleanly across 01, 04, 05, 06
                    int[] seq = comboStep == 0 ? new[] { 3, 4, 5 } : comboStep == 1 ? new[] { 0, 4, 5 } : new[] { 3, 5, 2 };
                    idx = seq[Mathf.Clamp(Mathf.FloorToInt(meleeClock * 0.65f), 0, seq.Length - 1)];
                }
                chosen = SafeGet(v.runnerMelee, idx);
                targetScaleX = RunnerVisualScale * 0.96f;
                targetScaleY = RunnerVisualScale * 0.96f;
                showWeapon = false;
            }
            else if (runner && runner.core && runner.core.Anchored)
            {
                // Density Anchor heavy slam dive
                chosen = SafeGet(v.runnerWall, 5);
                targetAngle = -14f;
                targetScaleX = RunnerVisualScale * 1.12f;
                targetScaleY = RunnerVisualScale * 1.08f;
                showWeapon = false;
            }
            else if (wall || move == KineticRunner.Move.WallRun || move == KineticRunner.Move.Mantle)
            {
                // Wall-Run frames 01..03 (cleanly cropped of drawn wall bar)
                wallClock += dt * 12f;
                int idx = Mathf.FloorToInt(wallClock) % 3;
                chosen = SafeGet(v.runnerWall, idx);
                targetScaleX = RunnerVisualScale * 1.08f;
                targetScaleY = RunnerVisualScale * 1.08f;
                showWeapon = false;
            }
            else if (move == KineticRunner.Move.WallKick)
            {
                // Wall-Kick frames 04..06
                wallClock += dt * 16f;
                int idx = Mathf.Clamp(3 + Mathf.FloorToInt(wallClock), 3, 5);
                chosen = SafeGet(v.runnerWall, idx);
                showWeapon = false;
            }
            else if (low || move == KineticRunner.Move.Slide)
            {
                // Crisp tactical slide silhouette (Melee_02)
                chosen = SafeGet(v.runnerMelee, 1);
                targetScaleX = RunnerVisualScale * 1.06f;
                targetScaleY = RunnerVisualScale * 1.06f;
                targetY = FeetOffsetY - 0.02f;
            }
            else if (airborne || move == KineticRunner.Move.Jump || move == KineticRunner.Move.Vault)
            {
                // Smooth airborne jump/vault ascent & descent silhouettes
                chosen = vy > 1.5f ? SafeGet(v.runnerWall, 4) : SafeGet(v.runnerWall, 5);
                targetAngle = Mathf.Clamp(vy * 1.1f, -14f, 12f);
                targetScaleX = RunnerVisualScale * 1.14f;
                targetScaleY = RunnerVisualScale * 1.14f;
            }
            else
            {
                // 8-Frame Ultra-Smooth Sprint Cycle driven by actual horizontal velocity
                float rate = Mathf.Lerp(2.5f, 18.5f, Mathf.Clamp01(vx / 11f));
                animClock += dt * rate;
                int idx = vx < 0.35f ? 0 : Mathf.FloorToInt(animClock) % 8;
                chosen = SafeGet(v.runnerSprint, idx);
            }

            if (chosen) bodyRenderer.sprite = chosen;

            // Smooth procedural posture easing (prevents jarring snaps)
            float ease = 1f - Mathf.Exp(-18f * dt);
            spriteNode.localPosition = Vector3.Lerp(spriteNode.localPosition, new Vector3(0f, targetY, 0f), ease);
            spriteNode.localScale = Vector3.Lerp(spriteNode.localScale, new Vector3(targetScaleX, targetScaleY, 1f), ease);
            spriteNode.localRotation = Quaternion.Slerp(spriteNode.localRotation, Quaternion.Euler(0f, 0f, targetAngle), ease);

            // Darker Cyberpunk Silhouette State Tinting (pure #000000 default)
            Color targetColor = Art.Ink;
            if (runner && runner.core)
            {
                if (runner.core.Phased) targetColor = new Color(0f, 0.92f, 1f, 0.58f);
                else if (runner.core.Siphoning) targetColor = new Color(0.08f, 0.02f, 0.04f, 1f);
            }
            bodyRenderer.color = Color.Lerp(bodyRenderer.color, targetColor, 1f - Mathf.Exp(-16f * dt));

            // Held Weapon Sprite synced to equipped weapon + mouse aim + fire recoil kick
            if (weaponRenderer && weaponPivot)
            {
                Sprite wSprite = SafeGet(v.weapons, game.weapon);
                weaponRenderer.enabled = showWeapon && wSprite != null && game.Playing;
                if (weaponRenderer.enabled)
                {
                    weaponRenderer.sprite = wSprite;
                    weaponRenderer.color = targetColor;
                    Vector2 dir = game.aim.sqrMagnitude > 0.001f ? game.aim.normalized : Vector2.right;
                    float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    recoilKick = Mathf.MoveTowards(recoilKick, 0f, dt * 7f);

                    Vector3 gripPos = low ? new Vector3(0.22f, -0.34f, 0f) : new Vector3(0.16f, 0.22f, 0f);
                    gripPos -= (Vector3)(dir * (recoilKick * 0.14f));
                    weaponPivot.localPosition = gripPos;
                    weaponPivot.localRotation = Quaternion.Euler(0f, 0f, deg + recoilKick * 12f);

                    bool flipY = dir.x < -0.15f;
                    // Firearms (0-2) in fb1226-5-extra face LEFT, so flipX=true aims RIGHT; Whip (3) & Charge (4) stay unflipped
                    weaponRenderer.flipX = game.weapon < 3;
                    weaponRenderer.flipY = flipY;
                }
            }
        }

        void UpdateEnemyAnimation(KineticSpriteVault v, float dt, float vx, float vy)
        {
            bool attacking = Time.time < attackUntil;
            Sprite chosen;

            if (agent.role == Role.Shield)
            {
                if (!agent.Heavy) chosen = SafeGet(v.shieldEnforcer, 2);
                else if (attacking) chosen = SafeGet(v.shieldEnforcer, 1);
                else chosen = SafeGet(v.shieldEnforcer, 0);
            }
            else
            {
                // Cyber-Interceptor & Retrieval Chaser use CyberInterceptor 01-03
                animClock += dt * (4f + Mathf.Clamp01(vx / 9f) * 9f);
                if (attacking) chosen = SafeGet(v.cyberInterceptor, 2);
                else if (airborne) chosen = SafeGet(v.cyberInterceptor, 1);
                else if (low) chosen = SafeGet(v.cyberInterceptor, 2);
                else
                {
                    int idx = vx < 0.4f ? 0 : (Mathf.FloorToInt(animClock) % 2);
                    chosen = SafeGet(v.cyberInterceptor, idx);
                }
            }

            if (chosen) bodyRenderer.sprite = chosen;

            float scaleX = facingLeft ? -EnemyVisualScale : EnemyVisualScale;
            float scaleY = low ? EnemyVisualScale * 0.72f : EnemyVisualScale;
            float bob = (!airborne && vx > 0.5f) ? Mathf.Abs(Mathf.Sin(animClock * 1.4f)) * 0.06f : 0f;
            spriteNode.localPosition = new Vector3(0f, FeetOffsetY + bob, 0f);
            spriteNode.localScale = new Vector3(scaleX, scaleY, 1f);
            spriteNode.localRotation = Quaternion.Euler(0f, 0f, airborne ? Mathf.Clamp(vy * 0.9f, -12f, 12f) : 0f);

            if (visorGlint)
            {
                visorGlint.transform.localPosition = new Vector3(facingLeft ? -0.16f : 0.16f, low ? 0.08f : 0.54f + bob, 0f);
            }
        }

        static Sprite SafeGet(Sprite[] arr, int index)
        {
            if (arr == null || arr.Length == 0) return null;
            return arr[Mathf.Clamp(index, 0, arr.Length - 1)];
        }
    }
}
