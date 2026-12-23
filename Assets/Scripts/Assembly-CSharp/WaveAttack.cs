using UnityEngine;

public class WaveAttack : MonoBehaviour
{
	private float lifeTime = 0.3f;

	private bool counter;

	// digAHole() is called every Update while the wave travels, but the legacy
	// code spawned a complete Boom1 particle burst for every ground piece on
	// every frame.  On the 2022 particle backend this quickly created hundreds
	// of overlapping particle systems and whited out the fight.  Keep deforming
	// the terrain every frame and throttle only the non-final burst effect.
	private float nextGroundBurstTime;

	private void Start()
	{
	}

	private void Update()
	{
		digAHole(base.transform.position + Vector3.up * 1.25f, 2f, base.transform.position);
		base.transform.position += 60f * base.transform.right * Time.deltaTime;
		AttackHitTest();
		lifeTime -= Time.deltaTime;
		if (lifeTime < 0f)
		{
			refreshGroundData();
			digAHole(base.transform.position + Vector3.up * 1.25f, 3f, base.transform.position, true);
			Object.Destroy(base.gameObject);
		}
		else if (!counter && Physics.CheckSphere(base.transform.position + Vector3.up, 0.8f))
		{
			digAHole(base.transform.position + Vector3.up * 1.25f, 3f, base.transform.position, true);
			refreshGroundData();
			Object.Destroy(base.gameObject);
		}
	}

	public void AttackHitTest(float R = 2f)
	{
		GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
		GameObject[] array2 = array;
		foreach (GameObject gameObject in array2)
		{
			if (gameObject == base.gameObject || !gameObject.GetComponent<Character>())
			{
				continue;
			}
			Character component = gameObject.GetComponent<Character>();
			if (!(Vector3.Distance(gameObject.transform.position, base.transform.position) < R))
			{
				continue;
			}
			if ((!component.m_FacingRight && base.transform.position.x + base.transform.right.x < base.transform.position.x) || (component.m_FacingRight && base.transform.position.x + base.transform.right.x > base.transform.position.x))
			{
				component.Flip();
			}
			float num = 0.1f;
			if (!counter && component.isCounterAttack())
			{
				Object.Instantiate(Resources.Load("JustBlock"), component.hitBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
				base.transform.Rotate(Vector3.up, 180f);
				base.transform.position += Vector3.up * 0.1f;
				lifeTime = 0.3f;
				counter = true;
			}
			else if (!component.isState("Dodge"))
			{
				if (component.isJustBlock())
				{
					num = 0.1f;
					Object.Instantiate(Resources.Load("JustBlock"), component.hitBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
				}
				else
				{
					component.hit(15f, 12f, 25);
					if (component.isBlockStance && component.isGround)
					{
						num += 0.05f;
						Object.Instantiate(Resources.Load("Flare 1"), component.hitBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
						digAHole(component.transform.position + Vector3.up * 1.8f, 2f, component.transform.position);
					}
					else
					{
						Object.Instantiate(Resources.Load("Flare"), component.hitBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
					}
				}
			}
			if (component.isJustBlock())
			{
				component.hitFreeze(num);
			}
			else
			{
				component.hitFreeze(num);
			}
			FollowThesePlayers.instance.shake(6, 2f);
			FollowThesePlayers.instance.RandomZoomIn(2f);
		}
	}

	private bool isVector3InBox(Vector3 point, Vector3 center, float R)
	{
		if (point.y > center.y + R)
		{
			return false;
		}
		if (point.y < center.y - R)
		{
			return false;
		}
		if (point.x > center.x + R)
		{
			return false;
		}
		if (point.x < center.x - R)
		{
			return false;
		}
		if (point.z > center.z + R)
		{
			return false;
		}
		if (point.z < center.z - R)
		{
			return false;
		}
		return true;
	}

	private void refreshGroundData()
	{
		GameObject[] grounds = GameManager.instance.grounds;
		foreach (GameObject gameObject in grounds)
		{
			Mesh mesh = gameObject.GetComponent<MeshFilter>().mesh;
			mesh.RecalculateBounds();
		}
	}

	private void digAHole(Vector3 center, float R, Vector3 boomPos, bool sound = false)
	{
		if (!GameManager.GroundDestroyer)
		{
			return;
		}
		GameObject[] grounds = GameManager.instance.grounds;
		foreach (GameObject gameObject in grounds)
		{
			Mesh mesh = gameObject.GetComponent<MeshFilter>().mesh;
			Vector3[] vertices = mesh.vertices;
			bool flag = false;
			for (int j = 0; j < vertices.Length; j++)
			{
				if (isVector3InBox(vertices[j], center, R) && Vector3.Distance(center, vertices[j]) < R)
				{
					vertices[j] = center - (center - vertices[j]).normalized * R;
					flag = true;
				}
			}
			if (flag)
			{
				mesh.vertices = vertices;
				gameObject.GetComponent<MeshCollider>().sharedMesh = mesh;
				gameObject.GetComponent<MeshCollider>().convex = true;
				if (sound)
				{
					Object.Instantiate(Resources.Load("Boom"), boomPos, Quaternion.Euler(0f, 0f, 0f));
				}
				else if (Time.time >= nextGroundBurstTime)
				{
					nextGroundBurstTime = Time.time + 0.12f;
					Object.Instantiate(Resources.Load("Boom1"), boomPos, Quaternion.Euler(0f, 0f, 0f));
				}
			}
		}
		GameObject[] grounds2 = GameManager.instance.grounds;
		foreach (GameObject gameObject2 in grounds2)
		{
			if (gameObject2.GetComponent<MeshCollider>().convex)
			{
				gameObject2.GetComponent<MeshCollider>().convex = false;
			}
		}
	}
}
