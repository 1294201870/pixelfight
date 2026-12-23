using UnityEngine;

public class CheckHitEnemy : MonoBehaviour
{
	private void OnTriggerStay(Collider other)
	{
		MonoBehaviour.print(other);
	}
}
