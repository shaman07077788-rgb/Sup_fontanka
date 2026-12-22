using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class SupRunSession : MonoBehaviour
{
    public static SupRunSession Instance { get; private set; }

    public SupRouteDirection Direction { get; private set; }
    public SupRunResult LastResult { get; private set; }
    public float FinalTime { get; private set; }
    public bool IsResolving => deathSequenceStarted || resolved;

    [SerializeField] private float deathEffectDuration = 1.8f;

    private GameObject player;
    private Health playerHealth;
    private InGameTime gameTime;
    private bool finishRequested;
    private bool deathRequested;
    private bool deathSequenceStarted;
    private bool resolved;

    private void Awake()
    {
        Instance = this;
        Direction = SupRunState.SelectedDirection;
        LastResult = null;
        FinalTime = 0f;
        SupControlState.Reset();

        ConfigurePlayer();
        ConfigureFinish();
        ConfigureBots();
    }

    private void ConfigurePlayer()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        playerHealth = player.GetComponent<Health>();
        ApplyAppearance(player.transform);

        if (Direction == SupRouteDirection.Forward) return;

        Vector3 startPosition = new Vector3(player.transform.position.x,
            player.transform.position.y, -770f);
        Quaternion startRotation = Quaternion.Euler(0f, 180f, 0f);
        SetPlayerPose(startPosition, startRotation);
    }

    private void SetPlayerPose(Vector3 position, Quaternion rotation)
    {
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = position;
            body.rotation = rotation;
        }

        player.transform.SetPositionAndRotation(position, rotation);
    }

    private static void ApplyAppearance(Transform playerRoot)
    {
        string[] heroNames = { "metarig6-11", "girl_supper", "racer 1" };
        int selectedHero = Mathf.Clamp(SupRunState.SelectedHero, 0, heroNames.Length - 1);
        for (int i = 0; i < heroNames.Length; i++)
        {
            Transform hero = FindDirectChild(playerRoot, heroNames[i]);
            if (hero != null) hero.gameObject.SetActive(i == selectedHero);
        }

        Transform board = FindChildRecursive(playerRoot, "sup2_2");
        if (board == null) return;

        Color[] boardColors =
        {
            new Color(0.9339623f, 0.14538093f, 0.14538093f, 1f),
            new Color(0f, 0.7905237f, 0.990566f, 1f),
            new Color(0.3490566f, 0.3490566f, 0.3490566f, 1f)
        };
        Color selectedColor = boardColors[Mathf.Clamp(SupRunState.SelectedBoard, 0, 2)];

        Renderer[] renderers = board.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && materials[i].name.IndexOf("plastic",
                    System.StringComparison.OrdinalIgnoreCase) >= 0)
                    materials[i].color = selectedColor;
            }
            renderer.materials = materials;
        }
    }

    private void ConfigureFinish()
    {
        FinishLineTrigger finish = FindObjectOfType<FinishLineTrigger>();
        if (finish == null || Direction == SupRouteDirection.Forward) return;

        finish.transform.position = new Vector3(0.17f, 12.6f, 31.17f);
    }

    private void ConfigureBots()
    {
        if (Direction == SupRouteDirection.Forward) return;

        NavAgentBot[] bots = FindObjectsOfType<NavAgentBot>();
        foreach (NavAgentBot bot in bots)
        {
            Vector3 position = bot.transform.position;
            position.z = -770f;
            Quaternion rotation = Quaternion.Euler(0f, 180f, 0f);

            NavMeshAgent agent = bot.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.Warp(position);
            else
                bot.transform.position = position;

            bot.transform.rotation = rotation;
        }
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName) return child;
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name == childName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindChildRecursive(parent.GetChild(i), childName);
            if (result != null) return result;
        }
        return null;
    }

    public void RequestPlayerFinish(Collider other)
    {
        if (resolved || deathSequenceStarted || other == null || !other.CompareTag("Player")) return;
        Health health = other.GetComponentInParent<Health>();
        if (health != null) playerHealth = health;
        finishRequested = true;
    }

    public void RequestPlayerDeath()
    {
        if (!resolved && !deathSequenceStarted) deathRequested = true;
    }

    private void LateUpdate()
    {
        if (resolved || deathSequenceStarted) return;

        bool dead = deathRequested || (playerHealth != null && playerHealth.HP <= 0f);
        if (dead)
        {
            BeginDeathSequence();
            return;
        }

        if (finishRequested)
            ResolveRun(true);
    }

    private void BeginDeathSequence()
    {
        deathSequenceStarted = true;
        finishRequested = false;
        deathRequested = false;
        SupControlState.Reset();
        CaptureFinalTime();

        if (player != null)
        {
            PersRBController controller = player.GetComponent<PersRBController>();
            if (controller != null) controller.enabled = false;

            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }

            Sinking sinking = player.GetComponent<Sinking>();
            if (sinking != null) sinking.PlayerSink();
        }

        StartCoroutine(CompleteDeathSequence());
    }

    private IEnumerator CompleteDeathSequence()
    {
        yield return new WaitForSeconds(deathEffectDuration);
        ResolveRun(false);
    }

    private void CaptureFinalTime()
    {
        if (gameTime == null) gameTime = FindObjectOfType<InGameTime>();
        if (gameTime != null)
        {
            gameTime.StopTimer();
            FinalTime = gameTime.PlayerTime;
        }
    }

    private void ResolveRun(bool success)
    {
        resolved = true;
        finishRequested = false;
        deathRequested = false;
        SupControlState.Reset();
        CaptureFinalTime();

        if (success)
            LastResult = SupRunState.RegisterSuccessfulFinish(Direction, FinalTime);

        EndGame endGame = FindObjectOfType<EndGame>();
        if (endGame == null)
        {
            Debug.LogError("SUP run: EndGame was not found; the run result cannot be shown.");
            return;
        }

        if (success) endGame.GameComplete();
        else endGame.GameFail();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
