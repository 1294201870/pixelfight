using UnityEngine;

public class SunMovement : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
		base.transform.RotateAround(Vector3.zero, Vector3.forward, 5f * Time.deltaTime);
	}
}
