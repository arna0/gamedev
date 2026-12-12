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
            chaser = Spawn(Role.Chaser, -11.5f, 0.92f);
            Spawn(Role.Interceptor, 20f, 0.92f);
            Spawn(Role.Drone, 31f, 4.1f);
            Spawn(Role.Shield, 43f, 0.92f);
            Spawn(Role.Turret, 55f, 2.8f);
            Spawn(Role.Interceptor, 71f, 0.92f);
            Spawn(Role.Drone, 83f, 4.6f);
            Spawn(Role.Shield, 96f, 0.92f);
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
