using UnityEngine;

public class FollowThesePlayers : MonoBehaviour
{
	private GameObject[] players;

	public static FollowThesePlayers instance;

	public Transform tmp;

	private int shakeTimes;

	private float shakeRange;

	private bool shakeFlip;

	private bool startR;

	private float startRtime;

	private GameObject rotateAroundTarget;

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		tmp.position = base.transform.position;
		tmp.rotation = base.transform.rotation;
	}

	public void shake(int time, float range)
	{
		shakeRange = range * 0.05f;
		shakeTimes = time;
	}

	public void RenewPlayerInfo()
	{
		players = GameObject.FindGameObjectsWithTag("Player");
	}

	public void RandomZoomIn(float amount)
	{
		base.transform.position += Vector3.forward;
		base.transform.position += Random.Range(-0.3f, 0.3f) * Vector3.right * amount;
		base.transform.position += Random.Range(-0.2f, 0.2f) * Vector3.up * amount;
	}

	public void startRotate(GameObject target)
	{
		if (target == null)
		{
			startR = false;
			Time.timeScale = 1f;
			return;
		}
		startR = true;
		Time.timeScale = 1f;
		startRtime = 0f;
		rotateAroundTarget = target;
	}

	private void Update()
	{
		if (players == null || players.Length < 1)
		{
			RenewPlayerInfo();
			return;
		}
		Vector3 zero = Vector3.zero;
		float num = float.MaxValue;
		float num2 = float.MinValue;
		float num3 = float.MinValue;
		float num4 = float.MaxValue;
		float num5 = float.MaxValue;
		int num6 = 0;
		GameObject[] array = players;
		foreach (GameObject gameObject in array)
		{
			if (gameObject == null)
			{
				RenewPlayerInfo();
				return;
			}
			if (!gameObject.GetComponent<Character>().isDead)
			{
				num6++;
				zero += gameObject.transform.position;
				num = Mathf.Min(gameObject.transform.position.x, num);
				num2 = Mathf.Max(gameObject.transform.position.x, num2);
				num3 = Mathf.Max(gameObject.transform.position.y, num3);
				num4 = Mathf.Min(gameObject.transform.position.y, num4);
				num5 = Mathf.Min(gameObject.transform.position.z, num5);
			}
		}
		float b = Mathf.Pow((num2 - num) * (num2 - num) + (num3 - num4) * (num3 - num4), 0.5f);
		b = Mathf.Max(5f, b);
		zero /= (float)num6;
		if (num6 <= 0)
		{
			return;
		}
		if (startR)
		{
			startRtime += Time.deltaTime;
			float b2 = Mathf.Abs(startRtime - 0.1f);
			b2 = Mathf.Max(0.05f, b2);
			Time.timeScale = b2;
			float num7 = Time.deltaTime * 35f;
			b = 200f * Mathf.Abs(startRtime - 0.1f);
			b = Mathf.Max(8f, b);
			tmp.position = rotateAroundTarget.transform.position + Vector3.up * b * 0.25f;
			tmp.RotateAround(base.transform.position, Vector3.up, num7 * 57.4f);
			tmp.position -= tmp.forward * b;
			base.transform.position = Vector3.Lerp(base.transform.position, tmp.position, Time.deltaTime * 20f);
			base.transform.LookAt(rotateAroundTarget.transform.position + Vector3.up);
			if (startRtime > 0.2f)
			{
				startR = false;
				Time.timeScale = 1f;
			}
			return;
		}
		base.transform.position = Vector3.Lerp(base.transform.position, zero - Vector3.forward * b + Vector3.up * 8f * b * 0.05f, Time.deltaTime * 10f);
		if (base.transform.position.z > num5 - 5f)
		{
			base.transform.position -= Vector3.forward * (base.transform.position.z - num5 + 5f);
		}
		tmp.position = base.transform.position;
		tmp.LookAt(zero);
		tmp.RotateAround(base.transform.position, Vector3.right, -10f);
		base.transform.rotation = Quaternion.Lerp(base.transform.rotation, tmp.rotation, Time.deltaTime * 3f);
		if (shakeTimes > 0)
		{
			if (shakeFlip)
			{
				base.transform.rotation = Quaternion.Euler(base.transform.rotation.eulerAngles.x + shakeRange, base.transform.rotation.eulerAngles.y, base.transform.rotation.eulerAngles.z);
			}
			else
			{
				base.transform.rotation = Quaternion.Euler(base.transform.rotation.eulerAngles.x - shakeRange, base.transform.rotation.eulerAngles.y, base.transform.rotation.eulerAngles.z);
			}
			shakeRange *= 0.95f;
			shakeFlip = !shakeFlip;
			if (shakeRange < 0.01f)
			{
				shakeTimes = 0;
			}
		}
	}
}
