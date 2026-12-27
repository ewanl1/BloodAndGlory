using System.Collections;
using BloodAndGlory.Combat.Core;
using BloodAndGlory.Combat.Runtime.Enemy;
using BloodAndGlory.Combat.Runtime.Training;
using BloodAndGlory.Combat.Runtime.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodAndGlory.Combat.Tests.PlayMode
{
    public sealed class PeasantRuntimePlayModeTests
    {
        [UnityTest]
        public IEnumerator Peasant_CombatTrainingScene_ApproachesAndProposesAttack()
        {
            yield return SceneManager.LoadSceneAsync("CombatTrainingScene", LoadSceneMode.Single);
            yield return null;

            var enemy = GameObject.Find("PeasantBrown_Combat");
            Assert.IsNotNull(enemy);

            var controller = enemy.GetComponent<EnemyCombatController>();
            Assert.IsNotNull(controller);

            HitProposal? proposedAttack = null;
            controller.AttackProposed += proposal => proposedAttack = proposal;

            yield return WaitForFiniteDistance(controller);
            var startingDistance = controller.DistanceToTarget;

            yield return WaitUntil(
                () => controller.DistanceToTarget < startingDistance - 0.1f,
                timeoutSeconds: 2.0f,
                $"Expected peasant to approach player. Start={startingDistance:0.00}, Current={controller.DistanceToTarget:0.00}, Movement={controller.MovementMode}, State={controller.State}.");

            yield return WaitUntil(
                () => proposedAttack.HasValue,
                timeoutSeconds: 8.0f,
                $"Expected peasant to emit an attack proposal. Distance={controller.DistanceToTarget:0.00}, Movement={controller.MovementMode}, State={controller.State}.");

            Assert.IsTrue(proposedAttack.Value.DefenderIsPlayer);
            Assert.AreEqual(1, proposedAttack.Value.DefenderId);
            Assert.AreEqual("broadsword", proposedAttack.Value.WeaponId);
            Assert.AreEqual(HurtboxRegion.Torso, proposedAttack.Value.Region);
        }

        [UnityTest]
        public IEnumerator Peasant_ResolvedDefenseCancelsPendingAttackAndAllowsLaterAttack()
        {
            yield return SceneManager.LoadSceneAsync("CombatTrainingScene", LoadSceneMode.Single);
            yield return null;

            var controller = GameObject.Find("PeasantBrown_Combat").GetComponent<EnemyCombatController>();
            var runtime = GameObject.Find("Combat Training Runtime").GetComponent<CombatTrainingRuntime>();
            GameObject.Find("Player Broadsword").GetComponent<WeaponSweepDriver>().enabled = false;
            var proposals = 0;
            controller.AttackProposed += _ => proposals++;

            yield return WaitUntil(() => controller.IsAttackActive, 8f, "Expected an attack commit.");

            Assert.AreEqual(0, proposals, "Expected to interrupt before the pending hit proposal.");
            // Exercise the actual runtime resolution path with deterministic contact results.
            var hit = controller.CreateAttackProposalForTests(Time.time);
            var unblocked = runtime.ResolveEnemyHitForRuntimeTests(hit, new BlockContext(false, false));
            Assert.AreEqual(CombatEventType.WouldHitPlayer, unblocked.Event.Type);
            Assert.IsTrue(controller.IsAttackActive, "An unblocked attack must not interrupt itself.");

            var blocked = runtime.ResolveEnemyHitForRuntimeTests(hit, new BlockContext(true, false));
            Assert.AreEqual(CombatEventType.Blocked, blocked.Event.Type);
            Assert.AreEqual(0, blocked.Event.Damage);
            Assert.AreEqual(EnemyCombatState.Recover, controller.State);
            Assert.IsFalse(controller.IsAttackActive);
            Assert.AreEqual((int)EnemyCombatState.Recover, controller.GetComponent<Animator>().GetInteger("CombatState"));
            Assert.IsFalse(controller.TryInterruptAttack(), "Repeated interruption must not restart recovery.");

            // Recovery is 0.9 s for the training peasant. No proposal from the cancelled attack
            // should be emitted during its original active window.
            var countAfterBlock = proposals;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(countAfterBlock, proposals);

            yield return WaitUntil(() => proposals > countAfterBlock, 8f, "Expected a new attack after recovery.");
        }

        [UnityTest]
        public IEnumerator Peasant_TrainingSceneGuardBlockInterruptsActualAttackProposal()
        {
            yield return SceneManager.LoadSceneAsync("CombatTrainingScene", LoadSceneMode.Single);
            yield return null;

            var enemy = GameObject.Find("PeasantBrown_Combat");
            var controller = enemy.GetComponent<EnemyCombatController>();
            var sword = GameObject.Find("Player Broadsword");
            // Prevent the scripted guard placement from itself damaging the enemy.
            sword.GetComponent<WeaponSweepDriver>().enabled = false;
            sword.GetComponent<Rigidbody>().isKinematic = true;

            var proposed = false;
            controller.AttackProposed += _ => proposed = true;
            yield return WaitUntil(() => controller.IsAttackActive, 8f, "Expected an attack commit.");

            // The training slice currently uses a proximity/direction guard test, not enemy blade contact.
            var direction = Camera.main != null
                ? Camera.main.transform.position - enemy.transform.position
                : enemy.transform.forward;
            sword.transform.position = enemy.transform.position + direction.normalized * 0.5f;

            yield return WaitUntil(() => proposed, 2f, "Expected the active attack to propose a hit.");
            Assert.AreEqual(EnemyCombatState.Recover, controller.State,
                "The runtime must interrupt the attack when its guard test resolves Blocked.");
            Assert.IsFalse(controller.IsAttackActive);
        }

        private static IEnumerator WaitForFiniteDistance(EnemyCombatController controller)
        {
            var deadline = Time.time + 1.0f;
            while (float.IsInfinity(controller.DistanceToTarget) && Time.time < deadline)
                yield return null;

            Assert.IsFalse(float.IsInfinity(controller.DistanceToTarget), "Enemy never resolved a finite target distance.");
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeoutSeconds, string failureMessage)
        {
            var deadline = Time.time + timeoutSeconds;
            while (!condition() && Time.time < deadline)
                yield return null;

            Assert.IsTrue(condition(), failureMessage);
        }
    }
}
