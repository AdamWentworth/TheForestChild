using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Represents a health bar UI element that visually displays the health of an entity.
/// </summary>
public class Healthbar : MonoBehaviour
{
    [SerializeField] private Image _healthBarSprite;
    [SerializeField] private float _healthLossDuration = 2f;
    private float _target = 1f;
    private Camera _cam;

    private void Start()
    {
        _cam = Camera.main;
    }

    /// <summary>
    /// Updates the health bar to reflect the current health as a proportion of the maximum health.
    /// </summary>
    /// <param name="maxHealth">The maximum health value. Must be greater than zero.</param>
    /// <param name="currentHealth">The current health value. Must be greater than or equal to zero and less than or equal to <paramref
    /// name="maxHealth"/>.</param>
    public void UpdateHealthBar(float maxHealth, float currentHealth)
    {
        _target = currentHealth / maxHealth;
    }

    private void Update()
    {
        transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position);
        _healthBarSprite.fillAmount = Mathf.MoveTowards(_healthBarSprite.fillAmount, _target, _healthLossDuration * Time.deltaTime);
    }
}
