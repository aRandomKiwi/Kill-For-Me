using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace aRandomKiwi.KFM
{
    public class JobDriver_EnemyKill : JobDriver
    {
        public Thing Target
        {
            get
            {
                Corpse corpse = this.Corpse;
                if (corpse != null)
                {
                    return corpse.InnerPawn;
                }
                return this.job.GetTarget(TargetIndex.A).Thing;
            }
        }

        public Pawn TargetPawn
        {
            get
            {
                if (cachedTargetPawn == null)
                {
                    cachedTargetPawn = Target as Pawn;
                }
                return cachedTargetPawn;
            }
        }

        private Corpse Corpse
        {
            get
            {
                return this.job.GetTarget(TargetIndex.A).Thing as Corpse;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<bool>(ref this.firstHit, "firstHit", false, false);
            Scribe_Values.Look<int>(ref this.mapUID, "HFM_mapUID", -1, false);
            Scribe_Values.Look<bool>(ref this.localAllowRangedAttack, "HFM_localAllowRangedAttack", false, false);
        }

        public override string GetReport()
        {
            if (this.Corpse != null)
            {
                return base.ReportStringProcessed(JobDefOf.HaulToCell.reportString);
            }
            return base.GetReport();
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            mapUID = this.pawn.Map.uniqueID;
            localAllowRangedAttack = Settings.allowRangedAttack;
            cachedTargetPawn = Target as Pawn;

            Comp_Killing ck = Utils.getCachedCKilling(this.pawn);
            if (ck != null)
            {
                ck.KFM_affected = true;
            }

            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // Restauration de la carte une seule fois au démarrage du job
            Map cmap = null;
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                if (Find.Maps[i].uniqueID == mapUID)
                {
                    cmap = Find.Maps[i];
                    break;
                }
            }

            Comp_Killing ck = Utils.getCachedCKilling(this.pawn);
            if (cmap != null && ck != null)
            {
                PMID = Utils.GCKFM.getPackMapID(cmap, ck.KFM_PID);
            }

            base.AddFinishAction(delegate
            {
                if (base.Map != null)
                {
                    base.Map.attackTargetsCache.UpdateTarget(this.pawn);
                }
                OnEndKillingTarget(cmap);
            });

            this.job.playerForced = true;

            if (cmap == null || ck == null)
            {
                yield break;
            }

            Toil initToil = new Toil();
            initToil.AddFinishAction(delegate
            {
                // Réutilise directement cmap sans re-parcourir Find.Maps
                Utils.GCKFM.incAffectedMember(cmap, ck.KFM_PID, this.job.loadID);
            });
            yield return initToil;

            yield return Toils_General.DoAtomic(delegate
            {
                if (base.Map != null)
                {
                    base.Map.attackTargetsCache.UpdateTarget(this.pawn);
                }
            });

            // Vérification si l'animal est déjà au point de rassemblement
            if (ck.KFM_waitingPoint.x >= 0 && pawn.Position.DistanceToSquared(ck.KFM_waitingPoint) <= 4)
            {
                ck.KFM_arrivedToWaitingPoint = true;
            }

            Action hitAction = delegate
            {
                Thing target = this.Target;
                if (target != null && this.pawn.meleeVerbs.TryMeleeAttack(target, this.job.verbToUse, this.firstHit))
                {
                    if (base.Map != null)
                    {
                        base.Map.attackTargetsCache.UpdateTarget(this.pawn);
                    }
                }
                this.firstHit = false;
            };

            // Attente que tous les membres de la meute soient arrivés au point de rassemblement
            if (!Utils.GCKFM.isPackArrivedToWaitingPoint(PMID))
            {
                Toil idle = new Toil();
                Toil gotoWaitingPoint = Toils_Goto
                    .GotoCell(ck.KFM_waitingPoint, PathEndMode.ClosestTouch)
                    .JumpIf(() => Find.TickManager.TicksGame % 60 == 0 && Utils.GCKFM.isPackArrivedToWaitingPoint(PMID), idle)
                    .EndOnDespawnedOrNull(TargetIndex.A, JobCondition.Succeeded);

                yield return gotoWaitingPoint;
                yield return Toils_General.Wait(15);
                yield return Toils_Goto
                    .GotoCell(ck.KFM_waitingPoint2, PathEndMode.ClosestTouch)
                    .JumpIf(() => Find.TickManager.TicksGame % 60 == 0 && Utils.GCKFM.isPackArrivedToWaitingPoint(PMID), idle);

                yield return idle;
                yield return Toils_Jump.JumpIf(gotoWaitingPoint, delegate
                {
                    this.job.playerForced = true;
                    ck.KFM_arrivedToWaitingPoint = true;

                    bool allArrived = Utils.GCKFM.isPackArrivedToWaitingPoint(PMID);
                    if (allArrived)
                    {
                        ck.KFM_arrivedToWaitingPoint = false;
                    }
                    return !allArrived;
                });
            }

            Toil nothing = new Toil();

            // Attaque à distance ou au corps-à-corps
            bool hasRanged = !Settings.ignoredRangedAttack.Contains(pawn.def.defName)
                && (localAllowRangedAttack || Settings.allowRangedAttack)
                && ((pawn.equipment != null && pawn.equipment.Primary != null && pawn.equipment.Primary.def.IsRangedWeapon)
                    || Utils.hasRemoteVerbAttack(pawn.verbTracker.AllVerbs, pawn));

            if (hasRanged)
            {
                Verb rangedVerb = null;
                if (!Settings.ignoredRangedAttack.Contains(pawn.def.defName) && (localAllowRangedAttack || Settings.allowRangedAttack))
                {
                    if (pawn.equipment != null && pawn.equipment.Primary != null && pawn.equipment.Primary.def.IsRangedWeapon)
                    {
                        rangedVerb = pawn.equipment.PrimaryEq.PrimaryVerb;
                    }
                    else
                    {
                        rangedVerb = Utils.getRemoteVerbAttack(pawn);
                    }
                }

                Log.Message("[KFM] RangedVerb=" + (rangedVerb != null ? rangedVerb.ToString() : "NULL"));
                if (rangedVerb != null)
                {
                    this.EndOnDespawnedOrNull(TargetIndex.A, JobCondition.Succeeded);

                    yield return Toils_General.DoAtomic(delegate
                    {
                        this.job.verbToUse = rangedVerb;
                    });

                    Toil doNothing = new Toil();
                    Toil gotoCastPos = Toils_Combat
                        .GotoCastPosition(TargetIndex.A, TargetIndex.None, false, 0.85f)
                        .JumpIf(() => Find.TickManager.TicksGame % 120 == 0, doNothing);

                    yield return gotoCastPos;
                    yield return doNothing;

                    Toil jumpIfCannotHit = Toils_Jump.JumpIfTargetNotHittable(TargetIndex.A, gotoCastPos);
                    yield return jumpIfCannotHit;

                    // On réassigne verbToUse juste avant chaque tir au cas où le toil précédent l'aurait réinitialisé
                    yield return Toils_General.DoAtomic(delegate
                    {
                        this.job.verbToUse = rangedVerb;
                    });

                    yield return Toils_Combat
                        .CastVerb(TargetIndex.A, false) // false = autorise le tir même si la cible bouge légèrement
                        .FailOn(OnFailAttack)
                        .JumpIf(() => !Settings.isAttackUntilDeathEnabled(pawn) && TargetPawn != null && TargetPawn.Downed, nothing);

                    yield return Toils_Jump.Jump(jumpIfCannotHit);
                }
                else
                {
                    yield return Toils_Combat
                        .FollowAndMeleeAttack(TargetIndex.A, hitAction)
                        .FailOn(OnFailAttack);
                }
            }
            else
            {
                yield return Toils_Combat
                    .FollowAndMeleeAttack(TargetIndex.A, hitAction)
                    .FailOn(OnFailAttack);
            }

            yield return nothing;
        }

        public bool OnFailAttack()
        {
            // Vérification rapide du timeout avant toute évaluation de cible
            if (Find.TickManager.TicksGame > this.startTick + Utils.maxTimeToKill)
            {
                LocalTargetInfo pos = this.job.GetTarget(TargetIndex.A);
                if (pos.IsValid && (pos.Cell - this.pawn.Position).LengthHorizontalSquared > 4)
                {
                    return true;
                }
            }

            Pawn targetPawn = this.TargetPawn;
            if (targetPawn != null && targetPawn.Downed && !Settings.isAttackUntilDeathEnabled(this.pawn))
            {
                return true;
            }

            return false;
        }

        public override void Notify_DamageTaken(DamageInfo dinfo)
        {
            base.Notify_DamageTaken(dinfo);
            if (dinfo.Def.ExternalViolenceFor(this.pawn) && dinfo.Def.isRanged && dinfo.Instigator != null && dinfo.Instigator != this.Target && !this.pawn.InMentalState && !this.pawn.Downed)
            {
                this.pawn.mindState.StartFleeingBecauseOfPawnAction(dinfo.Instigator);
            }
        }

        private void OnEndKillingTarget(Map fallbackMap)
        {
            Comp_Killing ck = Utils.getCachedCKilling(this.pawn);
            if (ck != null)
            {
                ck.KFM_affected = false;
                Map targetMap = pawn.Map ?? fallbackMap;
                if (targetMap != null)
                {
                    Utils.GCKFM.decAffectedMember(targetMap, ck.KFM_PID, this.job.loadID);
                }
            }
        }

        public int mapUID = 0;
        public bool manualStop = false;
        public string PMID;

        public bool localAllowRangedAttack = false;
        public const TargetIndex TargetInd = TargetIndex.A;
        private const TargetIndex CorpseInd = TargetIndex.A;
        private bool firstHit = true;
        private Pawn cachedTargetPawn = null;
    }
}