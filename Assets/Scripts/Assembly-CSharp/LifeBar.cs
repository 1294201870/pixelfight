using UnityEngine;
using UnityEngine.UI;

public class LifeBar : MonoBehaviour
{
	[SerializeField]
	private Image lifeBar;

	[SerializeField]
	private Image lifeBarY;

	[SerializeField]
	private Image lifeBarR;

	private float oldHP = 10000f;

	private float redPause;

	public Character target;

	private void Start()
	{
	}

	private void Update()
	{
		if (target == null)
		{
			lifeBarY.enabled = false;
			lifeBar.enabled = false;
			lifeBarR.enabled = false;
		}
		else
		{
			lifeBarY.enabled = true;
			lifeBar.enabled = true;
			lifeBarR.enabled = true;
			lifeBarY.rectTransform.sizeDelta = new Vector2(target.hp / (float)target.maxHP * lifeBar.rectTransform.sizeDelta.x, lifeBarY.rectTransform.sizeDelta.y);
			lifeBarR.rectTransform.sizeDelta = new Vector2(target.hurtHp / (float)target.maxHP * lifeBar.rectTransform.sizeDelta.x, lifeBarY.rectTransform.sizeDelta.y);
		}
	}
}
