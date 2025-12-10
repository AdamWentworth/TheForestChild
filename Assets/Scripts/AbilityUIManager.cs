using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Manages all ability- and status-related UI elements such as health,
/// seeds, interaction prompts, traversal abilities, and unlockable skills.
/// This script persists across scenes.
/// </summary>
public class AbilityUIManager : MonoBehaviour
{
    public static AbilityUIManager AbilityInstance { get; private set; }

    // ----------------------------
    // HEALTH UI
    // ----------------------------
    [Header("Health")]
    public List<Image> hearts;        // UI heart icons representing health
    public Sprite fullHeart;          // Sprite for full heart
    public Sprite emptyHeart;         // Sprite for empty heart

    // ----------------------------
    // SEED UI
    // ----------------------------
    [Header("Seeds")]
    public Image currentSeed;         // Main seed icon
    public Image backupSeed;          // Secondary seed icon
    public Sprite normalSeed;         // Normal seed icon
    public Sprite fireSeed;           // Fire seed icon

    public GameObject currentCount;   // Count display for selected seed
    public GameObject backupCount;    // Count display for backup seed
    public TMP_Text currentNum;       // Current seed count
    public TMP_Text backupNum;        // Backup seed count

    public GameObject seedGroup;      // UI group for seed display
    public GameObject backGroup;      // Fire seed UI group

    // ----------------------------
    // INTERACT UI
    // ----------------------------
    [Header("Interact")]
    public Image currentInteract;     // Icon for interaction type
    public Sprite block;              // Interaction with object
    public Sprite talk;               // Interaction with NPC

    // ----------------------------
    // JUMP / GLIDE UI
    // ----------------------------
    [Header("Jump")]
    public Image currentJump;         // Jump/glide icon
    public Sprite jump;               // Normal jump icon
    public Sprite leafGlide;          // Glide ability icon

    // ----------------------------
    // TRAVERSAL UI
    // ----------------------------
    [Header("Beanstalk")]
    public Image beanstalk;           // Beanstalk climb indicator

    [Header("Vine Latch")]
    public Image vineLatch;           // Vine latch UI prompt

    // ----------------------------
    // ABILITY DATA
    // ----------------------------
    [Header("Abilities")]
    public AbilitySkill normalSeedSkill;
    public AbilitySkill leafGlideSkill;
    public AbilitySkill beanstalkSkill;
    public AbilitySkill vineLatchSkill;

    // ----------------------------
    // CONSUMABLES
    // ----------------------------
    [Header("Consumables")]
    public ConsumableSkill fireSeedSkill;

    // ---------------------------------------------------------
    // LIFECYCLE
    // ---------------------------------------------------------
    private void Awake()
    {
        if (AbilityInstance == null)
        {
            AbilityInstance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        UpdateUI();
        UpdateCount();
        UpdateSelectedSeed(SeedType.Normal);
    }

    // ---------------------------------------------------------
    // HEALTH MANAGEMENT
    // ---------------------------------------------------------
    /// <summary>
    /// Updates the health UI based on current health value.
    /// Displays full or empty hearts.
    /// </summary>
    public void UpdateHealthUI(float currentHealth)
    {
        for (int i = 0; i < hearts.Count; i++)
        {
            if (i < currentHealth)
                hearts[i].sprite = fullHeart;
            else
                hearts[i].sprite = emptyHeart;
        }
    }

    // ---------------------------------------------------------
    // SEED SELECTION + COUNT
    // ---------------------------------------------------------
    /// <summary>
    /// Updates UI based on which seed type the player currently has selected.
    /// </summary>
    public void UpdateSelectedSeed(SeedType seedType)
    {
        if (seedType == SeedType.Normal)
        {
            currentSeed.sprite = normalSeed;
            backupSeed.sprite = fireSeed;
            currentCount.SetActive(false);
            backupCount.SetActive(true);
        }
        else
        {
            currentSeed.sprite = fireSeed;
            backupSeed.sprite = normalSeed;
            currentCount.SetActive(true);
            backupCount.SetActive(false);
        }
    }

    /// <summary>
    /// Updates on-screen seed counts for fire consumables.
    /// </summary>
    public void UpdateCount()
    {
        currentNum.text = fireSeedSkill.currentCount.ToString();
        backupNum.text = fireSeedSkill.currentCount.ToString();
    }

    /// <summary>
    /// Updates on-screen seed counts for fire consumables.
    /// </summary>
    public void UpdateUI()
    {
        seedGroup.SetActive(normalSeedSkill.isUnlocked);
        if (fireSeedSkill.isUnlocked)
        {
            backGroup.SetActive(fireSeedSkill.isUnlocked);
        }

        vineLatch.enabled = vineLatchSkill.isUnlocked;
            
        beanstalk.enabled = beanstalkSkill.isUnlocked;
    }

    // ---------------------------------------------------------
    // INTERACTION UI
    // ---------------------------------------------------------
    /// <summary>
    /// Shows the correct interaction icon depending on object type.
    /// </summary>
    public void UpdateInteractType(InteractableObject.InteractableObjectTypes? objectType)
    {
        if (objectType == InteractableObject.InteractableObjectTypes.Object)
        {
            currentInteract.sprite = block;
            currentInteract.enabled = true;

        }
        else if (objectType == InteractableObject.InteractableObjectTypes.Character)
        {
            currentInteract.sprite = talk;
            currentInteract.enabled = true;
        }
        else
        {
            currentInteract.enabled = false;
        }
    }

    // ---------------------------------------------------------
    // JUMP / GLIDE UI
    // ---------------------------------------------------------
    /// <summary>
    /// Changes jump icon depending on grounded state and glide unlock.
    /// </summary>
    public void UpdateJump(bool isGrounded)
    {
        if (isGrounded)
        {
            currentJump.sprite = jump;
            currentJump.enabled = true;
        }
        else if (leafGlideSkill.isUnlocked)
        {
            currentJump.sprite = leafGlide;
            currentJump.enabled = true;
        }
        else
        {
            currentJump.enabled = false;
        }
    }

    // ---------------------------------------------------------
    // TRAVERSAL (BEANSTALK, VINE LATCH)
    // ---------------------------------------------------------
    /// <summary>
    /// Shows traversal icons when the player is carrying a block.
    /// </summary>
    public void UpdateHeldBlock(bool heldBlock)
    {
        if (beanstalkSkill.isUnlocked) beanstalk.enabled = heldBlock;
        if (vineLatchSkill.isUnlocked) vineLatch.enabled = heldBlock;
    }

    /// <summary>
    /// Adjusts vine latch icon color depending on whether the player is near a valid latch target.
    /// </summary>
    public void UpdateVineLatch(Transform? target)
    {
        if (target != null && target.CompareTag("Latch Hook"))
        {
            vineLatch.color = Color.white;
        }
        else
        {
            Color color = Color.white;
            color.a = 0.5f;
            vineLatch.color = color;
        }
    }
}