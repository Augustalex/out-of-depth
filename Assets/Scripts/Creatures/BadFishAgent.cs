using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Opens its mouth when prey is near and snaps it shut when it bites.</summary>
    [RequireComponent(typeof(FishAgent), typeof(BadFishController))]
    public sealed class BadFishAgent : MonoBehaviour
    {
        [SerializeField] List<string> detectionTags = new();
        [SerializeField] float detectionRadius = 5f;
        [SerializeField, Tooltip("How long the mouth stays shut after a bite (seconds)")] float biteDuration = 0.5f;

        FishAgent agent;
        BadFishController controller;
        bool seesPrey;
        float biteEndTime;

        void Awake()
        {
            agent = GetComponent<FishAgent>();
            controller = GetComponent<BadFishController>();
            agent.WatchFor(CreatureTags.ToKinds(detectionTags), detectionRadius);
        }

        void OnEnable()
        {
            agent.TargetSightChanged += OnTargetSightChanged;
            agent.HurtPlayer += Bite;
        }

        void OnDisable()
        {
            agent.TargetSightChanged -= OnTargetSightChanged;
            agent.HurtPlayer -= Bite;
        }

        void Update() => controller.SetMouthOpen(seesPrey && Time.time >= biteEndTime);

        void OnTargetSightChanged(bool isInSight) => seesPrey = isInSight;

        void Bite()
        {
            biteEndTime = Time.time + biteDuration;
            controller.PlayBite();
        }
    }
}
