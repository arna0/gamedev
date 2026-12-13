using System.Collections.Generic;
using UnityEngine;

namespace KineticShadow.Escape
{
    public enum Role { Chaser, Shield, Drone, Interceptor, Turret }

    public sealed class NPCDirector : MonoBehaviour
    {
        public readonly List<Agent> units = new();
        public Agent chaser;
        public float Gap => chaser && !chaser.Dead ? game.Distance - chaser.Body.position.x : 99f;
        EscapeGame game;
        bool spawned, replacing;
        float inbound;
        int patrol;
        static readonly (Role role, float x)[] Patrols = {
            (Role.Interceptor, 201), (Role.Drone, 253), (Role.Turret, 320),
            (Role.Interceptor, 345), (Role.Drone, 407), (Role.Shield, 449),
            (Role.Turret, 469), (Role.Interceptor, 511), (Role.Drone, 590), (Role.Interceptor, 627)
        };
        public bool Inbound => replacing;

        public void RequestRelief(Agent old)
        {
            if (replacing || chaser != old || !game.Active) return;
            replacing = true;
            inbound = 2.8f;
            units.Remove(old);
            Destroy(old.gameObject);
            game.Cue("Hunter lost    /    Reinforcements inbound");
            game.audioFx.PlayAlert();
        }

        void Update()
        {
            if (!game.Active || game.Practice || !spawned) return;
            if (replacing)
            {
                inbound -= Time.deltaTime * game.clock.WorldTimeScale;
                if (inbound <= 0 && game.runner.Grounded)
                {
                    // Drop a new unit from above into clear space. Never move a live pursuer.
                    float x = game.Distance - 16f;
                    for (int i=0; i<16; i++, x-=1f)
                    {
                        var hit = Physics2D.Raycast(new Vector2(x,7),Vector2.down,7.5f,1<<Layers.Ground);
                        if (!hit || hit.point.y > 1f) continue;
                        game.fx.Shockwave(hit.point + Vector2.up*4, Art.Signal, 2f);
                        chaser = Spawn(Role.Chaser,x,5.5f);
                        replacing = false;
                        game.Cue("Hunter deployed behind you");
                        break;
                    }
                }
            }
            while (patrol < Patrols.Length && Patrols[patrol].x < game.Distance + 25)
            {
                var p = Patrols[patrol++];
                if (p.x > game.Distance + 2 && p.x < game.LevelEnd)
                    Spawn(p.role,p.x,p.role == Role.Drone || p.role == Role.Turret ? 4.4f : .92f);
            }
            for (int i=units.Count-1; i>=0; --i)
            {
                var unit = units[i];
                if (unit && (unit == chaser || unit.Body.position.x > game.Distance - 35f)) continue;
                if (unit) Destroy(unit.gameObject);
                units.RemoveAt(i);
            }
        }

        public void Init(EscapeGame owner)
        {
            game = owner;
            spawned = false;
            if (game.Playing) SpawnSquad();
        }

        public void SpawnSquad()
        {
            if (spawned || !game || game.Practice || game.Level==0) return;
            spawned = true;

            // The first roof is safe. Activate pursuit when the courier clears the glass.
            chaser = Spawn(Role.Chaser, game.Distance - 14f, 2.5f);
            if (game.Distance < 94.5f) Spawn(Role.Interceptor, 94.5f, 0.92f);
            if (game.Distance < 84.5f) Spawn(Role.Drone, 84.5f, 4.8f);
            if (game.Distance < 104.5f) Spawn(Role.Interceptor, 104.5f, 3.9f);
            if (game.Distance < 111.0f) Spawn(Role.Turret, 111.0f, 3.4f);
            if (game.Distance < 139.0f) Spawn(Role.Shield, 139.0f, 0.92f);
            if (game.Distance < 130.5f) Spawn(Role.Drone, 130.5f, 4.5f);
        }

        public Agent Spawn(Role role, float x, float y)
        {
            var a = Art.Node(transform, role.ToString(), x, y).gameObject.AddComponent<Agent>();
            a.Init(game, role);
            units.Add(a);
            return a;
        }
    }
}
