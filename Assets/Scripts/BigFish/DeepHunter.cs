using System.Collections;
using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using LightSnack.Simulation;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// The big fish in the deep. It hunts the player, followers and raiders alike, swallows small ones whole, and can
    /// be driven off or killed by enough of them.
    /// </summary>
    [RequireComponent(typeof(FishAgent), typeof(BigFishRig), typeof(BadFishController))]
    public sealed class DeepHunter : MonoBehaviour
    {
        const float Health = 55f;
        const float SnackReach = 3.2f;
        const float SnackTime = 0.16f;
        const float RestAfterSnack = 1.1f;
        /// <summary>Goes home when it gets this far away.</summary>
        const float Territory = 60f;

        static readonly Vector2 Gape = RigPiece.FromPixel(452f, 297f);
        static readonly Vector2 Tongue = RigPiece.FromPixel(414f, 322f);

        FishAgent agent;
        BigFishRig rig;
        BigMouth mouth;
        BadFishController controller;
        Vitals vitals;
        Vector2 home;
        bool isSwallowing;
        bool isGoingHome;
        float nextSnack;
        float nextLook;

        public static DeepHunter Create(Transform parent, Vector2 place)
        {
            GameObject made = Instantiate(GameContent.Get<GameObject>("BadFish"), LevelMap.Current.NearestOpen(place, 3.5f), Quaternion.identity, parent);
            return made.AddComponent<DeepHunter>();
        }

        void Start()
        {
            agent = GetComponent<FishAgent>();
            rig = GetComponent<BigFishRig>();
            mouth = GetComponent<BigMouth>();
            controller = GetComponent<BadFishController>();
            home = transform.position;
            agent.HuntFor(CreatureKind.Player | CreatureKind.Follower | CreatureKind.Raider, 24f);
            agent.WatchFor(CreatureKind.Player | CreatureKind.Follower | CreatureKind.Raider, 20f);
            vitals = gameObject.AddComponent<Vitals>().SetUp(Side.Monsters, Health, 3.2f);
            vitals.Hurt += (damage, _, _) =>
            {
                Splash.Blood(rig.Head.position, damage);
                if (damage > 5f) agent.BreakOff();
            };
            vitals.Died += _ => Die();
        }

        void FixedUpdate()
        {
            KeepToTerritory();
            if (isSwallowing || mouth.IsFull || Time.time < nextSnack || agent.Phase == HuntPhase.Recover) return;

            Vector2 gape = rig.PlaceInHead(Gape);
            foreach (ColonyFish fish in ColonyFish.All)
            {
                if (fish.IsGone || Vector2.Distance(fish.Position, gape) > SnackReach) continue;
                if (fish.Species.Role == Role.Tank)
                {
                    // Too tough to swallow, but it hurts.
                    fish.Vitals.TakeHit(7f, vitals, gape);
                    nextSnack = Time.time + RestAfterSnack;
                    Sounds.Play("hit_heavy", gape);
                    return;
                }
                StartCoroutine(Swallow(fish));
                return;
            }
        }

        void KeepToTerritory()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            float away = Vector2.Distance(transform.position, home);
            if (away > Territory && !isGoingHome) isGoingHome = true;
            else if (away < Territory * 0.4f && isGoingHome)
            {
                isGoingHome = false;
                agent.Go(default);
            }
            if (isGoingHome) agent.Go(new Errand { Kind = ErrandKind.Go, Target = home, Speed = 4f });
        }

        IEnumerator Swallow(ColonyFish fish)
        {
            isSwallowing = true;
            Transform prey = fish.transform;
            Vector2 from = prey.position;
            Vector3 size = prey.localScale;
            fish.Vanish();
            controller.Grip = 1f;
            for (float t = 0f; t < 1f && prey != null; t += Time.deltaTime / SnackTime)
            {
                prey.position = Vector2.Lerp(from, rig.PlaceInHead(Tongue), t * t);
                prey.localScale = size * Mathf.Lerp(1f, 0.6f, t);
                yield return null;
            }
            controller.Grip = 0f;
            Splash.Blood(rig.PlaceInHead(Tongue), 3f);
            Sounds.Play(EatingSounds.Large.Gulp, rig.Head.position);
            if (prey != null) Destroy(prey.gameObject);
            yield return new WaitForSeconds(0.25f);
            controller.Grip = null;
            nextSnack = Time.time + RestAfterSnack;
            isSwallowing = false;
        }

        void Die()
        {
            Vector2 place = transform.position;
            for (int i = 0; i < 6; i++) Splash.Blood(place + Random.insideUnitCircle * 4f, 5f);
            Splash.Debris(place, new Color(0.35f, 0.18f, 0.17f), 14, 7f, 0.8f);
            Crumb.Scatter(place, 22, transform.parent);
            Shake.Add(0.6f);
            Sounds.Play("roar", place, 1f, 0.7f);
            Sounds.Play(EatingSounds.Large.Spit, place);
            Destroy(gameObject);
        }
    }
}
