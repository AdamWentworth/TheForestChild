using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Unity.Multiplayer.Center.Common.Analytics;
using TMPro;

public class AbilityUIManager : MonoBehaviour
{
    public static AbilityUIManager AbilityInstance { get; private set; }

    [Header("Health")]
    public List<Image> hearts;
    public Sprite fullHeart;
    public Sprite emptyHeart;

    [Header("Seeds")]
    public Image currentSeed;     // icons for each seed
    public Image backupSeed;
    public Sprite normalSeed;
    public Sprite fireSeed;
    public GameObject currentCount;
    public GameObject backupCount;
    public TMP_Text currentNum;
    public TMP_Text backupNum;
    public GameObject seedGroup;
    public GameObject backGroup;

    [Header("interact")]
    public Image currentInteract;
    public Sprite block;
    public Sprite talk;

    [Header("jump")]
    public Image currentJump;
    public Sprite jump;
    public Sprite leafGlide;

    [Header("beanstalk")]
    public Image beanstalk;

    [Header("vineLatch")]
    public Image vineLatch;

    [Header("Abilities")]
    public AbilitySkill normalSeedSkill;
    public AbilitySkill leafGlideSkill;
    public AbilitySkill beanstalkSkill;
    public AbilitySkill vineLatchSkill;

    [Header("Consumables")]
    public ConsumableSkill fireSeedSkill;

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

    // ----------------------------
    // HEALTH
    // ----------------------------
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

    // ----------------------------
    // SEED SELECTION
    // ----------------------------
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

    public void UpdateCount()
    {
        currentNum.text = fireSeedSkill.currentCount.ToString();
        backupNum.text = fireSeedSkill.currentCount.ToString();
    }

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

    public void UpdateHeldBlock(bool heldBlock)
    {
        if (beanstalkSkill.isUnlocked) beanstalk.enabled = heldBlock;
        if (vineLatchSkill.isUnlocked) vineLatch.enabled = heldBlock;
    }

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