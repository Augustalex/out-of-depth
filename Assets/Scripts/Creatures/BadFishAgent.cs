using System.Collections.Generic;
using LightSnack.Simulation;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Stalks the player, winds up and lunges. <see cref="BigMouth"/> does the eating.</summary>
    [RequireComponent(typeof(FishAgent), typeof(BadFishController))]
    public sealed class BadFishAgent : MonoBehaviour
    {
        [SerializeField] List<string> detectionTags = new();
        [SerializeField] float detectionRadius = 5f;

        [Header("Attack")]
        [SerializeField, Tooltip("Winds up when prey is closer than this")] float lungeRange = 13f;
        [SerializeField, Tooltip("Warning before a lunge (seconds)")] float windUpTime = 0.7f;
        [SerializeField, Tooltip("Seconds")] float lungeTime = 0.75f;
        [SerializeField, Tooltip("Rest after a lunge (seconds)")] float recoverTime = 2f;
        [SerializeField, Tooltip("Time to turn around (seconds)")] float turnTime = 1.1f;

        FishAgent agent;
        BadFishController controller;
        bool seesPrey;

        void Awake()
        {
            agent = GetComponent<FishAgent>();
            controller = GetComponent<BadFishController>();
            agent.WatchFor(CreatureTags.ToKinds(detectionTags), detectionRadius);
            agent.Hunt(new HunterTraits
            {
                LungeRange = lungeRange,
                WindUpTime = windUpTime,
                LungeTime = lungeTime,
                RecoverTime = recoverTime,
                TurnTime = turnTime,
            });
        }

        void OnEnable() => agent.TargetSightChanged += OnTargetSightChanged;
        void OnDisable() => agent.TargetSightChanged -= OnTargetSightChanged;

        void Update() => controller.SetMouthOpen(seesPrey);

        void OnTargetSightChanged(bool isInSight) => seesPrey = isInSight;
    }
}
