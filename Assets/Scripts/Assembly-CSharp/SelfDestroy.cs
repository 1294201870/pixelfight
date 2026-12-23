using UnityEngine;

public class SelfDestroy : MonoBehaviour
{
	public float myTime = 5f;

	private void Start()
	{
	}

	private void Update()
	{
		myTime -= Time.deltaTime;
		if (myTime < 0f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
