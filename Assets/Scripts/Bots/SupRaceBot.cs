using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SupRaceBot : MonoBehaviour
{
    private static readonly float[] LaneChoices = { -12f, -6f, 0f, 6f, 12f, -2.5f, 2.5f, 9f };

    private readonly HashSet<Obstacle> contactedObstacles = new HashSet<Obstacle>();
    private readonly List<Obstacle> nearbyObstacles = new List<Obstacle>();

    private SupRunSession owner;
    private Rigidbody body;
    private CapsuleCollider triggerVolume;
    private CapsuleCollider solidVolume;
    private Animator[] animators;
    private bool[] hasMoveParameter;
    private bool[] hasVerticalParameter;
    private Collider[] scanResults;
    private Component targetItem;
    private System.Random tacticalRandom;

    private int directionSign = -1;
    private int botIndex;
    private float startZ;
    private float finishZ;
    private float homeLaneX;
    private float laneX;
    private float waterHeight;
    private float baseSpeed = 8f;
    private float impactMultiplier = 1f;
    private float impactEndTime;
    private float speedBoostMultiplier = 1f;
    private float speedBoostEndTime;
    private float nextRacerContactTime;

    private float health = 100f;
    private float stamina = 100f;
    private float recoveryTime;
    private float nextThinkTime;
    private float nextSprintDecision;
    private float sprintEndTime;
    private float thinkInterval = 0.45f;
    private float lookAhead = 20f;
    private float laneChangeSpeed = 2.8f;
    private float avoidanceSkill = 0.78f;
    private float itemInterest = 0.7f;
    private float sprintChance = 0.58f;
    private float sprintMinDuration = 1.4f;
    private float sprintMaxDuration = 3.2f;
    private bool wantsSprint;
    private bool sprintLocked;

    public bool Finished { get; private set; }
    public bool Eliminated { get; private set; }
    public float Progress { get; private set; }
    public float FinishTime { get; private set; }
    public float HP => health;
    public float SP => stamina;
    public float CurrentSpeed { get; private set; }
    public bool IsSprinting { get; private set; }
    public int MoneyCollected { get; private set; }
    public string DisplayName { get; private set; }
    public bool IsActiveRacer => !Finished && !Eliminated;
    public bool CanRacerContact => IsActiveRacer && Time.time >= nextRacerContactTime;
    public Vector3 Position => body != null ? body.position : transform.position;

    private void Awake()
    {
        NavAgentBot oldBot = GetComponent<NavAgentBot>();
        if (oldBot != null) oldBot.enabled = false;
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        PersRBController[] playerControllers = GetComponentsInChildren<PersRBController>(true);
        foreach (PersRBController controller in playerControllers) controller.enabled = false;
        Damageable[] damageables = GetComponentsInChildren<Damageable>(true);
        foreach (Damageable damageable in damageables) damageable.enabled = false;
        Health[] healthComponents = GetComponentsInChildren<Health>(true);
        foreach (Health healthComponent in healthComponents) healthComponent.enabled = false;
        Stamina[] staminaComponents = GetComponentsInChildren<Stamina>(true);
        foreach (Stamina staminaComponent in staminaComponents) staminaComponent.enabled = false;
        Sinking[] sinkingComponents = GetComponentsInChildren<Sinking>(true);
        foreach (Sinking sinking in sinkingComponents) sinking.enabled = false;
        BotAnimation[] oldAnimations = GetComponentsInChildren<BotAnimation>(true);
        foreach (BotAnimation animation in oldAnimations) animation.enabled = false;

        Rigidbody[] childBodies = GetComponentsInChildren<Rigidbody>(true);
        foreach (Rigidbody childBody in childBodies)
        {
            if (childBody.gameObject == gameObject) continue;
            childBody.isKinematic = true;
            childBody.useGravity = false;
            childBody.detectCollisions = false;
        }

        body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        CapsuleCollider[] capsules = GetComponents<CapsuleCollider>();
        triggerVolume = capsules.Length > 0 ? capsules[0] : gameObject.AddComponent<CapsuleCollider>();
        solidVolume = capsules.Length > 1 ? capsules[1] : gameObject.AddComponent<CapsuleCollider>();
        for (int i = 2; i < capsules.Length; i++) capsules[i].enabled = false;

        triggerVolume.isTrigger = true;
        triggerVolume.radius = 1.35f;
        triggerVolume.height = 3f;
        triggerVolume.center = new Vector3(0f, 0.8f, 0f);
        solidVolume.isTrigger = false;
        solidVolume.radius = 0.9f;
        solidVolume.height = 2.6f;
        solidVolume.center = new Vector3(0f, 0.8f, 0f);
        gameObject.tag = "Bot";
        scanResults = new Collider[96];

        animators = GetComponentsInChildren<Animator>(true);
        hasMoveParameter = new bool[animators.Length];
        hasVerticalParameter = new bool[animators.Length];
        for (int i = 0; i < animators.Length; i++)
        {
            AnimatorControllerParameter[] parameters = animators[i].parameters;
            foreach (AnimatorControllerParameter parameter in parameters)
            {
                if (parameter.name == "isMove") hasMoveParameter[i] = true;
                if (parameter.name == "verticalMove") hasVerticalParameter[i] = true;
            }
        }
    }

    public void Configure(SupRunSession session, int routeDirectionSign,
        float routeStartZ, float routeFinishZ, float startLaneX, float movementSpeed,
        SupDifficulty difficulty = SupDifficulty.Normal, int index = 0)
    {
        StopAllCoroutines();
        owner = session;
        botIndex = Mathf.Max(0, index);
        DisplayName = "Соперник " + (botIndex + 1);
        directionSign = routeDirectionSign < 0 ? -1 : 1;
        startZ = routeStartZ;
        finishZ = routeFinishZ;
        homeLaneX = Mathf.Clamp(startLaneX, -14f, 14f);
        laneX = homeLaneX;
        baseSpeed = Mathf.Max(0.5f, movementSpeed);
        Vector3 configuredPosition = transform.position;
        Quaternion configuredRotation = transform.rotation;
        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = configuredPosition;
            body.rotation = configuredRotation;
        }
        waterHeight = configuredPosition.y;
        tacticalRandom = new System.Random(1907 + botIndex * 113 + (int)difficulty * 1009);

        Finished = false;
        Eliminated = false;
        FinishTime = 0f;
        Progress = SupRaceState.RouteProgress(configuredPosition.z, startZ, finishZ);
        health = 100f;
        stamina = 100f;
        MoneyCollected = 0;
        CurrentSpeed = baseSpeed;
        IsSprinting = false;
        wantsSprint = false;
        sprintLocked = false;
        recoveryTime = 0f;
        sprintEndTime = 0f;
        nextSprintDecision = Time.time + 1.2f + botIndex * 0.17f;
        impactMultiplier = 1f;
        impactEndTime = 0f;
        speedBoostMultiplier = 1f;
        speedBoostEndTime = 0f;
        nextRacerContactTime = 0f;
        targetItem = null;
        contactedObstacles.Clear();
        nearbyObstacles.Clear();
        ApplyDifficulty(difficulty);
        nextThinkTime = Time.time + 0.2f + botIndex * 0.07f;

        if (body != null) body.detectCollisions = true;
        if (triggerVolume != null) triggerVolume.enabled = true;
        if (solidVolume != null) solidVolume.enabled = true;
    }

    private void ApplyDifficulty(SupDifficulty difficulty)
    {
        switch (difficulty)
        {
            case SupDifficulty.Easy:
                thinkInterval = 0.65f;
                lookAhead = 15f;
                laneChangeSpeed = 2f;
                avoidanceSkill = 0.55f;
                itemInterest = 0.45f;
                sprintChance = 0.38f;
                sprintMinDuration = 1f;
                sprintMaxDuration = 2.1f;
                break;
            case SupDifficulty.Hard:
                thinkInterval = 0.3f;
                lookAhead = 26f;
                laneChangeSpeed = 3.6f;
                avoidanceSkill = 0.93f;
                itemInterest = 0.9f;
                sprintChance = 0.78f;
                sprintMinDuration = 1.8f;
                sprintMaxDuration = 4.2f;
                break;
            default:
                thinkInterval = 0.45f;
                lookAhead = 20f;
                laneChangeSpeed = 2.8f;
                avoidanceSkill = 0.78f;
                itemInterest = 0.7f;
                sprintChance = 0.58f;
                sprintMinDuration = 1.4f;
                sprintMaxDuration = 3.2f;
                break;
        }
    }

    private void FixedUpdate()
    {
        if (!IsActiveRacer || owner == null || owner.IsResolving || EndGame.HasEnded)
        {
            CurrentSpeed = 0f;
            return;
        }

        float deltaTime = Time.fixedDeltaTime;
        UpdateTimedEffects();
        if (Time.time >= nextThinkTime)
        {
            nextThinkTime = Time.time + thinkInterval;
            Think();
        }
        UpdateSprintAndStamina(deltaTime);

        Vector3 position = Position;
        float sprintMultiplier = IsSprinting ? 1.875f : 1f;
        CurrentSpeed = baseSpeed * sprintMultiplier * impactMultiplier * speedBoostMultiplier;
        position.z += directionSign * CurrentSpeed * deltaTime;
        position.x = Mathf.MoveTowards(position.x, laneX, laneChangeSpeed * deltaTime);
        position.y = waterHeight;

        float progress = SupRaceState.RouteProgress(position.z, startZ, finishZ);
        if (progress >= 1f)
        {
            position.z = finishZ;
            progress = 1f;
            Finished = true;
            FinishTime = owner.ElapsedTime;
            CurrentSpeed = 0f;
            IsSprinting = false;
            SetContactVolumesEnabled(false);
            owner.NotifyBotFinished(this);
        }

        Progress = progress;
        if (body != null) body.MovePosition(position);
        else transform.position = position;
    }

    private void UpdateTimedEffects()
    {
        if (Time.time >= impactEndTime)
        {
            impactEndTime = 0f;
            impactMultiplier = 1f;
        }
        if (Time.time >= speedBoostEndTime)
        {
            speedBoostEndTime = 0f;
            speedBoostMultiplier = 1f;
        }
    }

    private void UpdateSprintAndStamina(float deltaTime)
    {
        IsSprinting = wantsSprint && !sprintLocked && stamina > 0f;
        if (IsSprinting)
        {
            recoveryTime = 0f;
            stamina = Mathf.Max(0f, stamina - 12f * deltaTime);
            if (stamina <= 0f)
            {
                sprintLocked = true;
                wantsSprint = false;
                IsSprinting = false;
            }
            return;
        }

        recoveryTime += deltaTime;
        if (recoveryTime >= 2f) stamina = Mathf.Min(100f, stamina + 6f * deltaTime);
        if (sprintLocked && stamina >= 25f)
        {
            sprintLocked = false;
            nextSprintDecision = Time.time + 1f;
        }
    }

    private void Think()
    {
        ScanObstacles();
        float currentDanger = LaneDanger(laneX);
        bool avoiding = currentDanger > 0.2f && tacticalRandom.NextDouble() <= avoidanceSkill;

        if (avoiding)
        {
            laneX = FindBestLane();
            targetItem = null;
        }
        else
        {
            if (targetItem == null)
            {
                laneX = homeLaneX;
                if (tacticalRandom.NextDouble() <= itemInterest) targetItem = FindItemTarget();
            }

            if (targetItem != null)
            {
                float ahead = (targetItem.transform.position.z - Position.z) * directionSign;
                if (ahead < -2f || LaneDangerAt(targetItem.transform.position.x,
                    targetItem.transform.position.z) > 0.5f)
                {
                    targetItem = null;
                    laneX = homeLaneX;
                }
                else
                {
                    laneX = Mathf.Clamp(targetItem.transform.position.x, -14f, 14f);
                }
            }
        }

        UpdateSprintPlan(LaneDanger(laneX) < 0.25f);
    }

    private void ScanObstacles()
    {
        nearbyObstacles.Clear();
        Vector3 center = Position + Vector3.forward * directionSign * (lookAhead * 0.5f);
        int count = Physics.OverlapSphereNonAlloc(center, lookAhead * 0.5f + 3f,
            scanResults, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Obstacle obstacle = scanResults[i].GetComponentInParent<Obstacle>();
            if (obstacle == null || nearbyObstacles.Contains(obstacle)) continue;
            float ahead = (obstacle.transform.position.z - Position.z) * directionSign;
            if (ahead >= -1f && ahead <= lookAhead + 4f) nearbyObstacles.Add(obstacle);
        }
    }

    private float LaneDanger(float candidateX)
    {
        float danger = 0f;
        for (int i = 0; i < nearbyObstacles.Count; i++)
        {
            Obstacle obstacle = nearbyObstacles[i];
            if (obstacle == null) continue;
            float ahead = (obstacle.transform.position.z - Position.z) * directionSign;
            if (ahead < -1f || ahead > lookAhead + 4f) continue;
            float lateral = Mathf.Abs(obstacle.transform.position.x - candidateX);
            const float dangerRadius = 2.5f;
            if (lateral >= dangerRadius) continue;
            float proximity = 1f + Mathf.Clamp01((lookAhead + 4f - ahead) / lookAhead);
            danger += (dangerRadius - lateral) * proximity;
        }
        return danger;
    }

    private float LaneDangerAt(float candidateX, float targetZ)
    {
        float danger = 0f;
        for (int i = 0; i < nearbyObstacles.Count; i++)
        {
            Obstacle obstacle = nearbyObstacles[i];
            if (obstacle == null) continue;
            if (Mathf.Abs(obstacle.transform.position.z - targetZ) > 5f) continue;
            float lateral = Mathf.Abs(obstacle.transform.position.x - candidateX);
            if (lateral < 2.5f) danger += 2.5f - lateral;
        }
        return danger;
    }

    private float FindBestLane()
    {
        float bestLane = laneX;
        float bestScore = float.MaxValue;
        for (int i = 0; i < LaneChoices.Length; i++)
        {
            float candidate = LaneChoices[i];
            float score = LaneDanger(candidate) * 4f;
            score += Mathf.Abs(candidate - Position.x) * 0.04f;
            score += Mathf.Abs(candidate - laneX) * 0.025f;
            if (score < bestScore)
            {
                bestScore = score;
                bestLane = candidate;
            }
        }
        return Mathf.Clamp(bestLane, -14f, 14f);
    }

    private Component FindItemTarget()
    {
        float scanDistance = lookAhead + 8f;
        Vector3 center = Position + Vector3.forward * directionSign * (scanDistance * 0.5f);
        int count = Physics.OverlapSphereNonAlloc(center, scanDistance * 0.5f + 2f,
            scanResults, ~0, QueryTriggerInteraction.Collide);

        Component best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Component candidate = null;
            float priority = 0f;

            MoneySack money = scanResults[i].GetComponentInParent<MoneySack>();
            if (money != null)
            {
                candidate = money;
                priority = 1.2f;
            }
            else
            {
                WaterBottle water = scanResults[i].GetComponentInParent<WaterBottle>();
                ColaCan cola = water == null ? scanResults[i].GetComponentInParent<ColaCan>() : null;
                Component staminaItem = water != null ? (Component)water : cola;
                if (staminaItem != null && stamina < 75f)
                {
                    candidate = staminaItem;
                    priority = 2.2f;
                }
                else
                {
                    SpeedBoostBottle boost = scanResults[i].GetComponentInParent<SpeedBoostBottle>();
                    if (boost != null && Time.time >= speedBoostEndTime)
                    {
                        candidate = boost;
                        priority = 1.5f;
                    }
                }
            }

            if (candidate == null) continue;
            Vector3 itemPosition = candidate.transform.position;
            float ahead = (itemPosition.z - Position.z) * directionSign;
            if (ahead < 3f || ahead > scanDistance || Mathf.Abs(itemPosition.x) > 14.5f) continue;
            if (LaneDangerAt(itemPosition.x, itemPosition.z) > 0.5f) continue;

            float score = Mathf.Abs(itemPosition.x - Position.x) * 0.16f + ahead * 0.025f - priority;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best;
    }

    private void UpdateSprintPlan(bool clearAhead)
    {
        if (!clearAhead)
        {
            wantsSprint = false;
            sprintEndTime = 0f;
            return;
        }

        if (Progress >= 0.76f && stamina > 8f)
        {
            wantsSprint = true;
            return;
        }

        if (Time.time < nextSprintDecision)
        {
            if (sprintEndTime > 0f && Time.time >= sprintEndTime)
            {
                wantsSprint = false;
                sprintEndTime = 0f;
            }
            return;
        }

        wantsSprint = tacticalRandom.NextDouble() <= sprintChance;
        if (wantsSprint)
        {
            float duration = RandomRange(sprintMinDuration, sprintMaxDuration);
            sprintEndTime = Time.time + duration;
            nextSprintDecision = sprintEndTime + RandomRange(1.5f, 3.5f);
        }
        else
        {
            sprintEndTime = 0f;
            nextSprintDecision = Time.time + RandomRange(0.8f, 2f);
        }
    }

    private float RandomRange(float minimum, float maximum)
    {
        return minimum + (float)tacticalRandom.NextDouble() * (maximum - minimum);
    }

    private void Update()
    {
        if (animators == null) return;
        bool moving = IsActiveRacer && owner != null && !owner.IsResolving && !EndGame.HasEnded;
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null) continue;
            if (hasMoveParameter[i]) animators[i].SetBool("isMove", moving);
            if (hasVerticalParameter[i]) animators[i].SetFloat("verticalMove", moving ? 1f : 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryApplyObstacle(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryApplyObstacle(collision.collider);
    }

    private void TryApplyObstacle(Collider other)
    {
        if (!IsActiveRacer || other == null) return;
        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null || !contactedObstacles.Add(obstacle)) return;

        if (obstacle.Damage > 0f) health = Mathf.Max(0f, health - obstacle.Damage);
        if (obstacle.StaminaDamage > 0f) stamina = Mathf.Max(0f, stamina - obstacle.StaminaDamage);

        if (obstacle.SlowdownDuration > 0f && obstacle.MovementMultiplier < 1f)
        {
            impactMultiplier = Time.time < impactEndTime
                ? Mathf.Min(impactMultiplier, obstacle.MovementMultiplier)
                : obstacle.MovementMultiplier;
            impactEndTime = Mathf.Max(impactEndTime, Time.time + obstacle.SlowdownDuration);
        }

        if (obstacle.PushSpeed > 0f)
        {
            float away = Position.x <= obstacle.transform.position.x ? -1f : 1f;
            laneX = Mathf.Clamp(laneX + away * obstacle.PushSpeed * 0.5f, -14f, 14f);
        }

        if (health <= 0f) Eliminate();
    }

    public void AddStamina(float amount)
    {
        if (!IsActiveRacer) return;
        stamina = Mathf.Min(100f, stamina + Mathf.Max(0f, amount));
        if (sprintLocked && stamina >= 25f) sprintLocked = false;
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        if (!IsActiveRacer) return;
        float clampedMultiplier = Mathf.Clamp(multiplier, 1f, 3f);
        if (duration <= 0f || clampedMultiplier <= 1f) return;
        speedBoostMultiplier = Time.time < speedBoostEndTime
            ? Mathf.Max(speedBoostMultiplier, clampedMultiplier)
            : clampedMultiplier;
        speedBoostEndTime = Mathf.Max(speedBoostEndTime, Time.time + duration);
    }

    public void CollectMoney(int amount)
    {
        if (!IsActiveRacer || amount <= 0) return;
        MoneyCollected += amount;
    }

    public void ApplyRacerContact(float side, float strength)
    {
        if (!CanRacerContact) return;
        float direction = side >= 0f ? 1f : -1f;
        float shift = Mathf.Clamp(strength, 0.4f, 2.5f);
        laneX = Mathf.Clamp(laneX + direction * shift, -14f, 14f);

        Vector3 position = Position;
        position.x = Mathf.Clamp(position.x + direction * Mathf.Min(0.35f, shift * 0.2f), -14.5f, 14.5f);
        if (body != null) body.MovePosition(position);
        else transform.position = position;

        impactMultiplier = Time.time < impactEndTime
            ? Mathf.Min(impactMultiplier, 0.85f)
            : 0.85f;
        impactEndTime = Mathf.Max(impactEndTime, Time.time + 0.45f);
        nextRacerContactTime = Time.time + 0.65f;
        targetItem = null;
    }

    private void Eliminate()
    {
        if (Eliminated || Finished) return;
        Eliminated = true;
        IsSprinting = false;
        wantsSprint = false;
        CurrentSpeed = 0f;
        targetItem = null;
        SetContactVolumesEnabled(false);
        if (owner != null) owner.NotifyBotEliminated(this);
        StartCoroutine(SinkAfterElimination());
    }

    private IEnumerator SinkAfterElimination()
    {
        float elapsed = 0f;
        const float duration = 2.5f;
        while (elapsed < duration)
        {
            float deltaTime = Time.deltaTime;
            elapsed += deltaTime;
            transform.position -= Vector3.up * (2f * deltaTime);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    private void SetContactVolumesEnabled(bool value)
    {
        if (body != null) body.detectCollisions = value;
        if (triggerVolume != null) triggerVolume.enabled = value;
        if (solidVolume != null) solidVolume.enabled = value;
    }
}
