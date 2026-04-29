using System.Collections;
using CookingSystem.Core;
using UnityEngine;
using UnityEngine.AI;


public class AnomalyNPC : CustomerNPCScript
{
    [Header("Anomaly Signs")]
    [SerializeField] private bool randomizeSingleSignOnSpawn = true;
    [SerializeField] private bool hasAbnormalFoodSign = true;
    [SerializeField] private bool hasAnomalySoundSign = true;
    [SerializeField] private bool hasAbnormalBodySign = true;
    [SerializeField] private bool hasEntrancePhenomenonSign = true;
    [SerializeField] private bool randomizeSingleBodyVisual = true;
    [SerializeField] private GameObject[] abnormalBodyVisuals;
    [SerializeField] private AudioSource strangeAudioSource;
    [SerializeField] private AudioClip strangeAudioClip;
    [SerializeField] private AudioClip[] strangeAudioClipOptions;
    [SerializeField, Range(0f, 1f)] private float strangeAudioVolume = 0.7f;
    [SerializeField] private GameObject entrancePhenomenonPrefab;
    [SerializeField] private GameObject[] entrancePhenomenonPrefabOptions;
    [SerializeField] private AudioClip entrancePhenomenonSound;
    [SerializeField] private AudioClip[] entrancePhenomenonSoundOptions;
    [SerializeField, Min(0f)] private float entrancePhenomenonLifeTime = 4f;
    [SerializeField] private float entrancePhenomenonTriggerDistance = 1.2f;

    [Header("Anomaly Dialogue Escalation")]
    [SerializeField, Min(1)] private int attackAfterQuestionCount = 3;

    [Header("Anomaly Attack")]
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float attackDistance = 1.6f;
    [SerializeField] private float maxChaseDuration = 8f;
    [SerializeField, Min(0.5f)] private float navMeshRecoverRadiusForAttack = 8f;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string attackAnimationTrigger = "Angry";

    private Coroutine attackRoutine;
    private Coroutine entrancePhenomenonRoutine;
    private Coroutine strangeAudioRoutine;
    private Transform entranceDoorTarget;
    private bool entrancePhenomenonPlayed;
    private int triggeredQuestionCount;
    private bool signsResolved;
    private bool activeAbnormalFoodSign;
    private bool activeAnomalySoundSign;
    private bool activeAbnormalBodySign;
    private bool activeEntrancePhenomenonSign;
    private int activeBodyVisualIndex = -1;
    private AudioClip activeStrangeAudioClip;
    private GameObject activeEntrancePhenomenonPrefab;
    private AudioClip activeEntrancePhenomenonSound;
    private static readonly int AttackTriggerHash = Animator.StringToHash("Angry");

    private enum AnomalySignType
    {
        AbnormalFood = 0,
        StrangeSound = 1,
        AbnormalBody = 2,
        EntrancePhenomenon = 3
    }

    protected override bool ShouldReactToTriggeredQuestion => true;
    protected override bool IsAnomalyCustomer => true;
    protected override bool SupportsForceReactionCommand => true;
    protected override bool HasAnomalyFoodSign => activeAbnormalFoodSign;
    protected override bool HasAnomalySoundSign => activeAnomalySoundSign;
    protected override bool HasAnomalyBodySign => activeAbnormalBodySign;
    protected override bool HasAnomalyEntranceSign => activeEntrancePhenomenonSign;

    public override bool ShouldUseAbnormalFoodOrder() => activeAbnormalFoodSign;

    public string GetSpawnDebugSummary()
    {
        ResolveSignsForCurrentSpawn();

        string bodyVisualName = "none";
        if (activeAbnormalBodySign && abnormalBodyVisuals != null)
        {
            if (activeBodyVisualIndex >= 0 && activeBodyVisualIndex < abnormalBodyVisuals.Length && abnormalBodyVisuals[activeBodyVisualIndex] != null)
            {
                bodyVisualName = abnormalBodyVisuals[activeBodyVisualIndex].name;
            }
            else
            {
                bodyVisualName = "all-enabled";
            }
        }

        return $"food={activeAbnormalFoodSign}, sound={activeAnomalySoundSign}({GetObjectDebugName(activeStrangeAudioClip)}), body={activeAbnormalBodySign}({bodyVisualName}), entrance={activeEntrancePhenomenonSign}(fx={GetObjectDebugName(activeEntrancePhenomenonPrefab)}, sfx={GetObjectDebugName(activeEntrancePhenomenonSound)})";
    }

    private void OnEnable()
    {
        ResolveSignsForCurrentSpawn();
        ApplyBodySign();
        EnsureStrangeAudioSourceConfigured();
    }

    private void OnDisable()
    {
        StopStrangeAudioLoop();
        StopStrangeAudio();
    }

    private void OnDestroy()
    {
        StopStrangeAudioLoop();
        StopStrangeAudio();
    }

    public void ConfigureEntrancePhenomenon(Transform entranceDoor)
    {
        ResolveSignsForCurrentSpawn();
        entranceDoorTarget = entranceDoor;
        TryStartEntrancePhenomenonWatcher();
        TryStartStrangeAudioWatcher();
    }

    protected override int RegisterTriggeredQuestion()
    {
        triggeredQuestionCount++;
        return triggeredQuestionCount;
    }

    protected override int GetTriggeredQuestionCount()
    {
        return triggeredQuestionCount;
    }

    protected override int GetDialogueReactionStage(int questionCount)
    {
        if (questionCount <= 0)
            return 0;

        if (questionCount == 1)
            return 1;

        if (questionCount == 2)
            return 2;

        return 3;
    }

    protected override void OnTriggeredQuestionAfterDialogue()
    {
        if (!HasForcedDialogueReaction() && triggeredQuestionCount < Mathf.Max(1, attackAfterQuestionCount))
        {
            return;
        }

        LockDialogueInteraction();

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
        }

        attackRoutine = StartCoroutine(AttackPlayerRoutine());
    }

    private IEnumerator AttackPlayerRoutine()
    {
        Transform playerTarget = FindPlayerTarget();
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        Animator animator = GetComponentInChildren<Animator>();

        if (playerTarget == null || agent == null)
        {
            attackRoutine = null;
            yield break;
        }

        SetBehaviorOverrideActive(true);

        if (!agent.enabled)
        {
            agent.enabled = true;
        }

        if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, Mathf.Max(0.5f, navMeshRecoverRadiusForAttack), NavMesh.AllAreas))
        {
            agent.Warp(navHit.position);
        }

        float originalSpeed = agent.speed;
        agent.speed = Mathf.Max(originalSpeed, chaseSpeed);
        agent.isStopped = false;

        float endTime = Time.time + Mathf.Max(0.5f, maxChaseDuration);
        bool canUseNavMeshChase = agent.enabled && agent.isOnNavMesh;

        while (Time.time < endTime && playerTarget != null)
        {
            if (canUseNavMeshChase)
            {
                agent.SetDestination(playerTarget.position);
            }
            else
            {
                Vector3 targetPos = playerTarget.position;
                targetPos.y = transform.position.y;
                transform.position = Vector3.MoveTowards(transform.position, targetPos, chaseSpeed * Time.deltaTime);

                Vector3 lookDir = targetPos - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), 8f * Time.deltaTime);
                }
            }

            float distance = Vector3.Distance(transform.position, playerTarget.position);
            if (distance <= attackDistance)
            {
                if (canUseNavMeshChase)
                {
                    agent.isStopped = true;
                }
                TriggerAttackAnimation(animator);
                break;
            }

            yield return null;
        }

        if (agent != null && agent.enabled)
        {
            if (canUseNavMeshChase)
            {
                agent.isStopped = true;
            }
            agent.speed = originalSpeed;
        }

        attackRoutine = null;
    }

    private Transform FindPlayerTarget()
    {
        if (!string.IsNullOrWhiteSpace(playerTag))
        {
            GameObject taggedPlayer = GameObject.FindGameObjectWithTag(playerTag);
            if (taggedPlayer != null)
            {
                return taggedPlayer.transform;
            }
        }

        PlayerInteract playerInteract = Object.FindFirstObjectByType<PlayerInteract>();
        if (playerInteract != null)
            return playerInteract.transform;

        if (Camera.main != null)
            return Camera.main.transform;

        return null;
    }

    private void TriggerAttackAnimation(Animator animator)
    {
        if (animator == null)
            return;

        if (!string.IsNullOrWhiteSpace(attackAnimationTrigger) && attackAnimationTrigger != "Angry")
        {
            animator.SetTrigger(attackAnimationTrigger);
            return;
        }

        animator.SetTrigger(AttackTriggerHash);
    }

    private void ApplyBodySign()
    {
        if (abnormalBodyVisuals == null)
            return;

        for (int i = 0; i < abnormalBodyVisuals.Length; i++)
        {
            if (abnormalBodyVisuals[i] != null)
            {
                bool shouldEnable = activeAbnormalBodySign &&
                                    (activeBodyVisualIndex < 0 || i == activeBodyVisualIndex);
                abnormalBodyVisuals[i].SetActive(shouldEnable);
            }
        }
    }

    private void EnsureStrangeAudioSourceConfigured()
    {
        if (!activeAnomalySoundSign)
            return;

        if (strangeAudioSource == null)
            strangeAudioSource = GetComponent<AudioSource>();

        if (strangeAudioSource == null)
            strangeAudioSource = gameObject.AddComponent<AudioSource>();

        strangeAudioSource.playOnAwake = false;
        strangeAudioSource.loop = false;
        strangeAudioSource.volume = strangeAudioVolume;
    }

    private void PlayStrangeAudioOneShot()
    {
        if (!activeAnomalySoundSign || strangeAudioSource == null || activeStrangeAudioClip == null)
            return;

        strangeAudioSource.volume = strangeAudioVolume;
        strangeAudioSource.PlayOneShot(activeStrangeAudioClip);
    }

    private void StopStrangeAudio()
    {
        if (strangeAudioSource != null && strangeAudioSource.isPlaying)
        {
            strangeAudioSource.Stop();
        }
    }

    private void TryStartEntrancePhenomenonWatcher()
    {
        if (!activeEntrancePhenomenonSign || entrancePhenomenonPlayed || entranceDoorTarget == null)
            return;

        if (entrancePhenomenonRoutine != null)
        {
            StopCoroutine(entrancePhenomenonRoutine);
        }

        entrancePhenomenonRoutine = StartCoroutine(WaitForEntrancePhenomenon());
    }

    private void TryStartStrangeAudioWatcher()
    {
        EnsureStrangeAudioSourceConfigured();

        if (!activeAnomalySoundSign || entranceDoorTarget == null || activeStrangeAudioClip == null || strangeAudioSource == null)
            return;

        StopStrangeAudioLoop();
        strangeAudioRoutine = StartCoroutine(PlayStrangeAudioFromEntranceRoutine());
    }

    private IEnumerator WaitForEntrancePhenomenon()
    {
        float triggerDistance = Mathf.Max(0.25f, entrancePhenomenonTriggerDistance);

        while (!entrancePhenomenonPlayed && entranceDoorTarget != null)
        {
            if (Vector3.Distance(transform.position, entranceDoorTarget.position) <= triggerDistance)
            {
                TriggerEntrancePhenomenon();
                break;
            }

            yield return null;
        }

        entrancePhenomenonRoutine = null;
    }

    private IEnumerator PlayStrangeAudioFromEntranceRoutine()
    {
        float triggerDistance = Mathf.Max(0.25f, entrancePhenomenonTriggerDistance);

        while (entranceDoorTarget != null && Vector3.Distance(transform.position, entranceDoorTarget.position) > triggerDistance)
        {
            yield return null;
        }

        if (entranceDoorTarget == null)
        {
            strangeAudioRoutine = null;
            yield break;
        }

        PlayStrangeAudioOneShot();
        strangeAudioRoutine = null;
    }

    private void ResolveSignsForCurrentSpawn()
    {
        if (signsResolved)
            return;

        signsResolved = true;

        if (randomizeSingleSignOnSpawn)
        {
            activeAbnormalFoodSign = false;
            activeAnomalySoundSign = false;
            activeAbnormalBodySign = false;
            activeEntrancePhenomenonSign = false;

            AnomalySignType selectedSign = (AnomalySignType)Random.Range(0, 4);
            switch (selectedSign)
            {
                case AnomalySignType.AbnormalFood:
                    activeAbnormalFoodSign = true;
                    break;
                case AnomalySignType.StrangeSound:
                    activeAnomalySoundSign = true;
                    break;
                case AnomalySignType.AbnormalBody:
                    activeAbnormalBodySign = true;
                    break;
                case AnomalySignType.EntrancePhenomenon:
                    activeEntrancePhenomenonSign = true;
                    break;
            }
        }
        else
        {
            activeAbnormalFoodSign = hasAbnormalFoodSign;
            activeAnomalySoundSign = hasAnomalySoundSign;
            activeAbnormalBodySign = hasAbnormalBodySign;
            activeEntrancePhenomenonSign = hasEntrancePhenomenonSign;
        }

        ResolveSignVariants();
    }

    private void TriggerEntrancePhenomenon()
    {
        entrancePhenomenonPlayed = true;

        if (activeEntrancePhenomenonPrefab != null)
        {
            GameObject effectInstance = Instantiate(
                activeEntrancePhenomenonPrefab,
                entranceDoorTarget != null ? entranceDoorTarget.position : transform.position,
                Quaternion.identity);

            if (entrancePhenomenonLifeTime > 0f)
            {
                Destroy(effectInstance, entrancePhenomenonLifeTime);
            }
        }

        if (activeEntrancePhenomenonSound != null)
        {
            AudioSource.PlayClipAtPoint(activeEntrancePhenomenonSound, transform.position);
        }
    }

    private void ResolveSignVariants()
    {
        activeBodyVisualIndex = -1;
        activeStrangeAudioClip = null;
        activeEntrancePhenomenonPrefab = null;
        activeEntrancePhenomenonSound = null;

        if (activeAnomalySoundSign)
        {
            activeStrangeAudioClip = PickRandomOption(strangeAudioClipOptions, strangeAudioClip);
        }

        if (activeAbnormalBodySign && abnormalBodyVisuals != null && abnormalBodyVisuals.Length > 0 && randomizeSingleBodyVisual)
        {
            activeBodyVisualIndex = Random.Range(0, abnormalBodyVisuals.Length);
        }

        if (activeEntrancePhenomenonSign)
        {
            activeEntrancePhenomenonPrefab = PickRandomOption(entrancePhenomenonPrefabOptions, entrancePhenomenonPrefab);
            activeEntrancePhenomenonSound = PickRandomOption(entrancePhenomenonSoundOptions, entrancePhenomenonSound);
        }
    }

    private void StopStrangeAudioLoop()
    {
        if (strangeAudioRoutine != null)
        {
            StopCoroutine(strangeAudioRoutine);
            strangeAudioRoutine = null;
        }
    }

    private static T PickRandomOption<T>(T[] options, T fallback) where T : Object
    {
        if (options == null || options.Length == 0)
        {
            return fallback;
        }

        int startIndex = Random.Range(0, options.Length);
        for (int i = 0; i < options.Length; i++)
        {
            int index = (startIndex + i) % options.Length;
            if (options[index] != null)
            {
                return options[index];
            }
        }

        return fallback;
    }

    private static string GetObjectDebugName(Object target)
    {
        return target != null ? target.name : "none";
    }
}
