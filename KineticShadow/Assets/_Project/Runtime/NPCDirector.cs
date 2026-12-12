using System.Collections.Generic;
using UnityEngine;

namespace KineticShadow.Escape
{
    public enum Role { Chaser, Shield, Drone, Interceptor, Turret }
    public sealed class NPCDirector : MonoBehaviour
    {
        public readonly List<Agent> units=new();
        public Agent chaser;
        public float Gap => chaser && !chaser.Dead ? game.Distance-chaser.Body.position.x:99;
        EscapeGame game;
        public void Init(EscapeGame owner)
        {
            game=owner;
            if(!game.Playing) return;
            chaser=Spawn(Role.Chaser,-11.5f,.92f);
            Spawn(Role.Interceptor,20,.92f);
            Spawn(Role.Drone,31,4.1f);
            Spawn(Role.Shield,43,.92f);
            Spawn(Role.Turret,55,2.8f);
            Spawn(Role.Interceptor,71,.92f);
            Spawn(Role.Drone,83,4.6f);
            Spawn(Role.Shield,96,.92f);
        }
        public Agent Spawn(Role role,float x,float y)
        {
            var a=Art.Node(transform,role.ToString(),x,y).gameObject.AddComponent<Agent>();
            a.Init(game,role);
            units.Add(a);
            return a;
        }
    }
}
