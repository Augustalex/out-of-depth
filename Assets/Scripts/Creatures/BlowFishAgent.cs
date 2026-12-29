using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Puffs up while a threat is near, calms down a while after, and gulps when relaxed.</summary>
    [RequireComponent(typeof(FishAgent), typeof(BlowFishController))]
    public sealed class BlowFishAgent : MonoBehaviour
    {
        [SerializeField] List<string> detectionTags = new();
        [SerializeField] float detectionRadius = 5f;
        [SerializeField, Tooltip("Seconds without a target before it shrinks again")] float shrinkCooldown = 3f;

        [Header("Gulping while small")]
        [SerializeField] float minTimeBetweenMouthOpen = 2f;
        [SerializeField] float maxTimeBetweenMouthOpen = 5f;
        [SerializeField] float mouthOpenDuration = 0.5f;

        FishAgent agent;
        BlowFishController controller;
        bool seesTarget;
        float shrinkTime;
        float nextMouthTime;

        void Awake()
        {
            agent = GetComponent<FishAgent>();
            controller = GetComponent<BlowFishController>();
            agent.WatchFor(CreatureTags.ToKinds(detectionTags), detectionRadius);
            ScheduleGulp();
        }

        void OnEnable() => agent.TargetSightChanged += OnTargetSightChanged;
        void OnDisable() => agent.TargetSightChanged -= OnTargetSightChanged;

        /// <summary>Puffs up against something that it doesn't look for by itself, and calms down a while after the last call.</summary>
        public void Brace()
        {
            controller.SetPuffed(true);
            shrinkTime = Time.time + shrinkCooldown;
        }

        void OnTargetSightChanged(bool isInSight)
        {
            seesTarget = isInSight;
            if (isInSight) controller.SetPuffed(true);
            else shrinkTime = Time.time + shrinkCooldown;
        }

        void Update()
        {
            if (controller.IsPuffed)
            {
                if (seesTarget || Time.time < shrinkTime) return;
                controller.SetPuffed(false);
                ScheduleGulp();
            }
            else if (Time.time >= nextMouthTime)
            {
                bool open = !controller.IsMouthOpen;
                controller.SetMouthOpen(open);
                if (open) nextMouthTime = Time.time + mouthOpenDuration;
                else ScheduleGulp();
            }
        }

        void ScheduleGulp() => nextMouthTime = Time.time + Random.Range(minTimeBetweenMouthOpen, maxTimeBetweenMouthOpen);
    }
}
