using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;

namespace LightSnack
{
    /// <summary>One wiggling transform. Vectors hold squish X, squish Y and rotation (radians), in that order.</summary>
    struct FlutterMotion
    {
        public quaternion RestRotation;
        public float3 RestScale;
        public float3 Amount;
        public float3 Frequency;
        public float Responsiveness;
        public float TimeOffset;
        public float TargetIntensity;
        public float Intensity;
        public bool IsAtRest;
    }

    /// <summary>Animates every <see cref="FlutterDriver"/> in one Burst job instead of one Update call each.</summary>
    static class FlutterBatch
    {
        static readonly List<FlutterDriver> drivers = new();
        static NativeList<FlutterMotion> motions;
        static TransformAccessArray transforms;
        static JobHandle job;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            drivers.Clear();
            Release();
        }

        public static void Add(FlutterDriver driver, in FlutterMotion motion)
        {
            Complete();
            if (!motions.IsCreated)
            {
                motions = new NativeList<FlutterMotion>(256, Allocator.Persistent);
                transforms = new TransformAccessArray(256);
            }
            driver.BatchIndex = drivers.Count;
            drivers.Add(driver);
            motions.Add(motion);
            transforms.Add(driver.transform);
        }

        public static void Remove(FlutterDriver driver)
        {
            int index = driver.BatchIndex;
            if (index < 0 || !motions.IsCreated) return;

            Complete();
            int last = drivers.Count - 1;
            drivers[index] = drivers[last];
            drivers[index].BatchIndex = index;
            drivers.RemoveAt(last);
            motions.RemoveAtSwapBack(index);
            transforms.RemoveAtSwapBack(index);
            driver.BatchIndex = -1;
            if (drivers.Count == 0) Release();
        }

        public static void SetIntensity(int index, float intensity)
        {
            Complete();
            motions.ElementAt(index).TargetIntensity = intensity;
        }

        public static void Schedule(float time, float deltaTime)
        {
            Complete();
            if (motions.IsCreated)
                job = new FlutterJob { Motions = motions.AsArray(), Time = time, DeltaTime = deltaTime }.Schedule(transforms);
        }

        public static void Complete() => job.Complete();

        static void Release()
        {
            Complete();
            if (motions.IsCreated) motions.Dispose();
            if (transforms.isCreated) transforms.Dispose();
        }

        [BurstCompile]
        struct FlutterJob : IJobParallelForTransform
        {
            public NativeArray<FlutterMotion> Motions;
            public float Time;
            public float DeltaTime;

            public void Execute(int index, TransformAccess transform)
            {
                FlutterMotion motion = Motions[index];
                motion.Intensity = math.lerp(motion.Intensity, motion.TargetIntensity,
                    math.saturate(DeltaTime * motion.Responsiveness));

                bool isAtRest = motion.Intensity < 0.001f;
                if (!isAtRest || !motion.IsAtRest)
                {
                    float3 wave = isAtRest
                        ? float3.zero
                        : math.sin((Time + motion.TimeOffset) * motion.Frequency) * motion.Amount * motion.Intensity;
                    transform.localRotation = math.mul(motion.RestRotation, quaternion.RotateZ(wave.z));
                    transform.localScale = motion.RestScale * new float3(1f + wave.xy, 1f);
                }
                motion.IsAtRest = isAtRest;
                Motions[index] = motion;
            }
        }
    }
}
