using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SupRaceBot : MonoBehaviour
{
    private readonly HashSet<Obstacle> contactedObstacles = new HashSet<Obstacle>();

    private SupRunSession owner;
    private Rigidbody body;
    private Animator[] animators;
    private bool[] hasMoveParameter;
    private bool[] hasVerticalParameter;
    private int directionSign = -1;
    private float startZ;
    private float finishZ;
    private float laneX;
    private float waterHeight;
    private float speed = 8f;
    private float impactMultiplier = 1f;
    private float impactEndTime;

    public bool Finished { get; private set; }
    public float Progress { get; private set; }
    public float FinishTime { get; private set; }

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
        foreach (Health health in healthComponents) health.enabled = false;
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

        CapsuleCollider trigger = GetComponent<CapsuleCollider>();
        if (trigger == null) trigger = gameObject.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.1f;
        trigger.height = 3f;
        trigger.center = new Vector3(0f, 0.8f, 0f);
        gameObject.tag = "Bot";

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
        float routeStartZ, float routeFinishZ, float startLaneX, float movementSpeed)
    {
        owner = session;
        directionSign = routeDirectionSign < 0 ? -1 : 1;
        startZ = routeStartZ;
        finishZ = routeFinishZ;
        laneX = Mathf.Clamp(startLaneX, -14f, 14f);
        speed = Mathf.Max(0.5f, movementSpeed);
        waterHeight = transform.position.y;
        Progress = SupRaceState.RouteProgress(transform.position.z, startZ, finishZ);
        Finished = false;
        FinishTime = 0f;
        impactMultiplier = 1f;
        impactEndTime = 0f;
        contactedObstacles.Clear();
    }

    private void FixedUpdate()
    {
        if (Finished || owner == null || owner.IsResolving || EndGame.HasEnded) return;

        if (Time.time >= impactEndTime)
        {
            impactEndTime = 0f;
            impactMultiplier = 1f;
        }

        Vector3 position = body != null ? body.position : transform.position;
        position.z += directionSign * speed * impactMultiplier * Time.fixedDeltaTime;
        position.x = Mathf.MoveTowards(position.x, laneX, 2f * Time.fixedDeltaTime);
        position.y = waterHeight;

        float progress = SupRaceState.RouteProgress(position.z, startZ, finishZ);
        if (progress >= 1f)
        {
            position.z = finishZ;
            Finished = true;
            FinishTime = owner.ElapsedTime;
        }

        Progress = progress;
        if (body != null) body.MovePosition(position);
        else transform.position = position;
    }

    private void Update()
    {
        if (animators == null) return;
        bool moving = !Finished && owner != null && !owner.IsResolving && !EndGame.HasEnded;
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null) continue;
            if (hasMoveParameter[i]) animators[i].SetBool("isMove", moving);
            if (hasVerticalParameter[i]) animators[i].SetFloat("verticalMove", moving ? 1f : 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Finished || other == null) return;
        Obstacle obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle == null || !contactedObstacles.Add(obstacle)) return;

        if (obstacle.SlowdownDuration > 0f && obstacle.MovementMultiplier < 1f)
        {
            impactMultiplier = Time.time < impactEndTime
                ? Mathf.Min(impactMultiplier, obstacle.MovementMultiplier)
                : obstacle.MovementMultiplier;
            impactEndTime = Mathf.Max(impactEndTime, Time.time + obstacle.SlowdownDuration);
        }

        if (obstacle.PushSpeed > 0f)
        {
            float away = transform.position.x <= obstacle.transform.position.x ? -1f : 1f;
            laneX = Mathf.Clamp(laneX + away * obstacle.PushSpeed * 0.5f, -14f, 14f);
        }
    }
}
