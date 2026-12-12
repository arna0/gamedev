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
        bool spawned;

        public void Init(EscapeGame owner)
        {
            game = owner;
            spawned = false;
            if (game.Playing) SpawnSquad();
        }

        public void SpawnSquad()
        {
            if (spawned || !game) return;
            spawned = true;

            // Relentless Hunter Chaser + tactical multi-tier squad encounters across the 145 m parkour run!
            chaser = Spawn(Role.Chaser, -10.5f, 0.92f);

            Spawn(Role.Interceptor, 19.5f, 0.92f);
            Spawn(Role.Drone, 29.5f, 4.4f);
            Spawn(Role.Shield, 42.5f, 0.92f);
            Spawn(Role.Turret, 54.5f, 3.0f);
            Spawn(Role.Interceptor, 67.5f, 3.65f);   // Elevated catwalk flanker!
            Spawn(Role.Shield, 74.0f, 0.92f);
            Spawn(Role.Drone, 84.5f, 4.8f);
            Spawn(Role.Interceptor, 97.5f, 0.92f);
            Spawn(Role.Turret, 111.0f, 3.4f);
            Spawn(Role.Shield, 121.0f, 0.92f);
            Spawn(Role.Drone, 130.5f, 4.5f);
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
