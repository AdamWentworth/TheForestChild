using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class SpiderBossController : EnemyController
{
    [Header("Jump Attack")]
    [SerializeField] private float jumpCooldown = 5f;
    [SerializeField] private float jumpAnticipationTime = 0.5f;
    
    [Header("Jump Indicator - Decal")]
    [SerializeField] private Material decalMaterial;
    [SerializeField] private float decalSize = 3f;
    
    private bool isJumping = false;
    private bool canJump = true;
    private bool isTargeting = false;
    private Vector3 jumpTarget;
    private GameObject decalIndicator;
    private Renderer decalRenderer;
    private Material decalInstanceMaterial;
    
    // Animation hashes
    private readonly int jumpHash = Animator.StringToHash("Jump");
    private readonly int isJumpingHash = Animator.StringToHash("IsJumping");

    // Shader property IDs - use these instead of direct color access
    private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMapID = Shader.PropertyToID("_BaseMap");
    private static readonly int TilingID = Shader.PropertyToID("_Tiling");
    private static readonly int OpacityID = Shader.PropertyToID("_Opacity");

    protected override void Update()
    {
        if (isDead) return;

        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, playerLayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, playerLayer);

        // Update decal position during targeting phase
        if (isTargeting && decalIndicator != null)
        {
            UpdateDecalPosition();
        }

        if (!isJumping && !isTargeting)
        {
            if (playerInSightRange && playerInAttackRange)
            {
                AttackPlayer();
            }
            else if (playerInSightRange && !playerInAttackRange)
            {
                ChasePlayer();
            }
            else
            {
                Patrol();
            }
        }

        UpdateAnimation();
        CheckHealth();
    }

    private IEnumerator JumpCooldownRoutine()
    {
        while (!isDead)
        {
            yield return new WaitForSeconds(jumpCooldown);
            
            if (!isDead && playerInSightRange && !playerInAttackRange && canJump && !isJumping && !isTargeting)
            {
                StartJumpTargeting();
            }
        }
    }

    private void StartJumpTargeting()
    {
        if (isJumping || !canJump || isTargeting) return;

        isTargeting = true;
        canJump = false;
        
        CreateDecalIndicator();
        StartCoroutine(TargetingSequence());
    }

    private void CreateDecalIndicator()
    {
        if (decalMaterial != null && decalIndicator == null)
        {
            // Create decal GameObject
            decalIndicator = GameObject.CreatePrimitive(PrimitiveType.Quad);
            decalIndicator.name = "JumpDecalIndicator";
            decalIndicator.layer = LayerMask.NameToLayer("Ignore Raycast");
            
            // Remove collider
            Destroy(decalIndicator.GetComponent<Collider>());
            
            // Set up renderer and material
            decalRenderer = decalIndicator.GetComponent<Renderer>();
            decalInstanceMaterial = new Material(decalMaterial);
            decalRenderer.material = decalInstanceMaterial;
            
            // Initial setup
            decalIndicator.transform.localScale = Vector3.one * decalSize;
            decalIndicator.transform.rotation = Quaternion.Euler(90, 0, 0);
            
            // Initialize material properties safely
            InitializeDecalMaterial();
        }
        
        if (decalIndicator != null)
        {
            decalIndicator.SetActive(true);
            ResetDecalMaterial();
        }
    }

    private void InitializeDecalMaterial()
    {
        if (decalInstanceMaterial == null) return;

        // Set initial properties based on what the shader supports
        if (decalInstanceMaterial.HasProperty(BaseColorID))
        {
            decalInstanceMaterial.SetColor(BaseColorID, new Color(1, 0, 0, 0f)); // Red, fully transparent
        }
        
        if (decalInstanceMaterial.HasProperty(OpacityID))
        {
            decalInstanceMaterial.SetFloat(OpacityID, 0f);
        }
        
        if (decalInstanceMaterial.HasProperty(TilingID))
        {
            decalInstanceMaterial.SetVector(TilingID, Vector2.one);
        }
    }

    private void ResetDecalMaterial()
    {
        if (decalInstanceMaterial == null) return;

        // Reset to initial transparent state
        if (decalInstanceMaterial.HasProperty(BaseColorID))
        {
            decalInstanceMaterial.SetColor(BaseColorID, new Color(1, 0, 0, 0f));
        }
        
        if (decalInstanceMaterial.HasProperty(OpacityID))
        {
            decalInstanceMaterial.SetFloat(OpacityID, 0f);
        }
    }

    private void UpdateDecalPosition()
    {
        if (decalIndicator != null)
        {
            Vector3 decalPosition = GetGroundPosition(player.position);
            decalIndicator.transform.position = decalPosition;
        }
    }

    private Vector3 GetGroundPosition(Vector3 worldPosition)
    {
        RaycastHit hit;
        if (Physics.Raycast(worldPosition + Vector3.up * 10f, Vector3.down, out hit, 20f, groundLayer))
        {
            return hit.point + Vector3.up * 0.1f;
        }
        return worldPosition;
    }

    private IEnumerator TargetingSequence()
    {
        float targetingTimer = 0f;
        
        while (targetingTimer < jumpAnticipationTime)
        {
            if (isDead) 
            {
                CleanupDecal();
                yield break;
            }
            
            targetingTimer += Time.deltaTime;
            float progress = targetingTimer / jumpAnticipationTime;
            
            // Animate decal opacity using supported properties
            UpdateDecalOpacity(progress);
            
            yield return null;
        }

        LockTargetAndJump();
    }

    private void UpdateDecalOpacity(float progress)
    {
        if (decalInstanceMaterial == null) return;

        float opacity = Mathf.Clamp01(progress);
        
        // Try different property names that might exist in decal shaders
        if (decalInstanceMaterial.HasProperty(OpacityID))
        {
            decalInstanceMaterial.SetFloat(OpacityID, opacity);
        }
        else if (decalInstanceMaterial.HasProperty(BaseColorID))
        {
            Color currentColor = decalInstanceMaterial.GetColor(BaseColorID);
            currentColor.a = opacity;
            decalInstanceMaterial.SetColor(BaseColorID, currentColor);
        }
    }

    private void LockTargetAndJump()
    {
        jumpTarget = GetJumpTarget();
        
        if (decalIndicator != null)
        {
            Vector3 finalPos = GetGroundPosition(jumpTarget);
            decalIndicator.transform.position = finalPos;
            
            StartCoroutine(DecalLockEffect());
        }
        
        StartCoroutine(JumpExecution());
    }

    private IEnumerator DecalLockEffect()
    {
        if (decalInstanceMaterial == null) yield break;
        
        // Quick white flash to indicate lock
        if (decalInstanceMaterial.HasProperty(BaseColorID))
        {
            Color originalColor = decalInstanceMaterial.GetColor(BaseColorID);
            Color flashColor = new Color(1, 1, 1, originalColor.a); // White but same alpha
            
            decalInstanceMaterial.SetColor(BaseColorID, flashColor);
            yield return new WaitForSeconds(0.1f);
            decalInstanceMaterial.SetColor(BaseColorID, originalColor);
        }
    }

    private IEnumerator JumpExecution()
    {
        isTargeting = false;
        isJumping = true;
        
        Vector3 lookDirection = (jumpTarget - transform.position).normalized;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
        
        agent.isStopped = true;
        anim.SetTrigger(jumpHash);
        anim.SetBool(isJumpingHash, true);
        
        yield return StartCoroutine(FadeOutDecal(0.3f));
    }

    private IEnumerator FadeOutDecal(float duration)
    {
        if (decalInstanceMaterial == null) yield break;
        
        float timer = 0f;
        float startOpacity = GetCurrentDecalOpacity();
        
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float progress = timer / duration;
            float currentOpacity = Mathf.Lerp(startOpacity, 0f, progress);
            
            UpdateDecalOpacity(currentOpacity);
            yield return null;
        }
        
        if (decalIndicator != null)
        {
            decalIndicator.SetActive(false);
        }
    }

    private float GetCurrentDecalOpacity()
    {
        if (decalInstanceMaterial == null) return 0f;
        
        if (decalInstanceMaterial.HasProperty(OpacityID))
        {
            return decalInstanceMaterial.GetFloat(OpacityID);
        }
        else if (decalInstanceMaterial.HasProperty(BaseColorID))
        {
            return decalInstanceMaterial.GetColor(BaseColorID).a;
        }
        
        return 0f;
    }

    private Vector3 GetJumpTarget()
    {
        Vector3 target = player.position;
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(target, out hit, 5.0f, NavMesh.AllAreas))
        {
            return hit.position;
        }
        
        return target;
    }

    public void OnJumpAnimationEnd()
    {
        if (isJumping)
        {
            CompleteJump();
        }
    }

    private void CompleteJump()
    {
        Debug.Log("Jump Finished");
        
        isJumping = false;
        anim.SetBool(isJumpingHash, false);
        
        agent.isStopped = false;
        agent.Warp(transform.position);
        CleanupDecal();

        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }
        
        StartCoroutine(ResetJumpCooldown());
    }

    private void CleanupDecal()
    {
        if (decalIndicator != null)
        {
            decalIndicator.SetActive(false);
        }
    }

    private IEnumerator ResetJumpCooldown()
    {
        yield return new WaitForSeconds(1f);
        canJump = true;
    }

    protected override void AttackPlayer()
    {
        if (isJumping || isTargeting) return;
        base.AttackPlayer();
    }

    protected override void ChasePlayer()
    {
        if (isJumping || isTargeting) return;
        base.ChasePlayer();
    }

    protected override void Start()
    {
        base.Start();
        // DebugMaterialProperties();
        StartCoroutine(JumpCooldownRoutine());
    }

    private void OnDestroy()
    {
        if (decalInstanceMaterial != null)
        {
            Destroy(decalInstanceMaterial);
        }
        if (decalIndicator != null)
        {
            Destroy(decalIndicator);
        }
    }

    private void DebugMaterialProperties()
    {
    if (decalMaterial != null)
    {
        Debug.Log("Available properties in decal material:");
        Shader shader = decalMaterial.shader;
        int propertyCount = shader.GetPropertyCount();
        for (int i = 0; i < propertyCount; i++)
        {
            string propertyName = shader.GetPropertyName(i);
            Debug.Log($"Property {i}: {propertyName} (Type: {shader.GetPropertyType(i)})");
        }
    }
    }
}