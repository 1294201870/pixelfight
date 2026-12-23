using UnityEngine;

public class CharacerAI : MonoBehaviour
{
	private Character character;

	public float readyDistance = 4f;

	public float blockRate = 5f;

	public int attackRate = 5;

	public int dodgeRate = 30;

	private bool attack;

	private GameObject target;

	private float myDitstance;

	private bool randomWalk;

	public float randomWalkRate = 30f;

	private Vector3 randomPosition;

	public bool isEverybodyInvolve = true;

	private void Start()
	{
		character = base.gameObject.GetComponent<Character>();
	}

	private void Update()
	{
		if (character.isDead)
		{
			return;
		}
		if (target == null || target.GetComponent<Character>().isDead)
		{
			findTarget();
		}
		else
		{
			if (character.isStateTag("hit") || character.isStateTag("attack"))
			{
				return;
			}
			float num = base.transform.position.x - target.transform.position.x;
			float num2 = base.transform.position.z - target.transform.position.z;
			myDitstance = Mathf.Pow(num * num + num2 * num2, 0.5f);
			if (!character.isState("Run") && !character.isState("RunSlide"))
			{
				character.FaceToTarget(target.transform.position);
			}
			if (character.isGround)
			{
				if (myDitstance < 2f)
				{
					if (myDitstance < 1f)
					{
						attack = true;
					}
					else
					{
						if (Random.Range(0, 100) < dodgeRate)
						{
							character.dodgeForAI();
							return;
						}
						if (Random.Range(0, 100) < 80)
						{
							attack = true;
						}
					}
				}
				if (myDitstance < 3f && target.GetComponent<Character>().isAttacking() && Random.Range(0, 50) < dodgeRate)
				{
					character.dodgeForAI();
					return;
				}
			}
			if (randomWalk)
			{
				if (!character.isBlockStance)
				{
					character.toBlockStance();
				}
				character.moveTowards(randomPosition);
				if (Random.Range(0, 1000) < 30)
				{
					randomWalk = false;
				}
				if (myDitstance > readyDistance + 2f)
				{
					randomWalk = false;
				}
				if (Random.Range(0, 100) < 1)
				{
					longRangeAttack();
				}
			}
			else if (attack)
			{
				character.FaceToTarget(target.transform.position);
				if (character.isBlockStance)
				{
					character.toNormalStance();
				}
				if (myDitstance > readyDistance + 3f)
				{
					attack = false;
					if (Random.Range(0, 100) < 10)
					{
						longRangeAttack();
					}
				}
				else if (!character.isGround && Random.Range(0, 100) < 40)
				{
					if (Random.Range(0, 100) < 40)
					{
						character.attack(0);
					}
					else if (Random.Range(0, 100) < 40)
					{
						character.attack(1);
					}
					else
					{
						character.attack(3);
					}
					attack = false;
				}
				else if (myDitstance < 2f)
				{
					if (!character.isGround)
					{
						if (Random.Range(0, 100) < 40)
						{
							character.attack(0);
						}
						else if (Random.Range(0, 100) < 40)
						{
							character.attack(1);
						}
						else
						{
							character.attack(3);
						}
					}
					else if (Random.Range(0, 100) < 40)
					{
						character.attack(0);
					}
					else if (Random.Range(0, 100) < 40)
					{
						character.attack(1);
					}
					else
					{
						character.attack(3);
					}
					attack = false;
					findTarget();
				}
				else
				{
					character.moveTowards(target.transform.position);
					if (Random.Range(0, 100) < 10)
					{
						longRangeAttack();
					}
				}
			}
			else if (myDitstance < readyDistance)
			{
				if (Random.Range(0, 200) < attackRate && !character.isGround)
				{
					if (Random.Range(0, 100) > 60)
					{
						character.attack(1);
					}
					else
					{
						character.attack(3);
					}
					return;
				}
				if (Random.Range(0, 1000) < 30)
				{
					findRandomPt();
					return;
				}
				if (character.isBlockStance)
				{
					if ((float)Random.Range(0, 1000) < blockRate * 2f)
					{
						character.toNormalStance();
					}
					if (Random.Range(0, 200) < attackRate)
					{
						attack = true;
					}
				}
				else if ((float)Random.Range(0, 1000) < blockRate)
				{
					character.toBlockStance();
				}
				if (Random.Range(0, 1000) < attackRate)
				{
					attack = true;
				}
				if (!(myDitstance > readyDistance + 2f))
				{
				}
			}
			else if (myDitstance < readyDistance * 2f)
			{
				if ((float)Random.Range(0, 1000) < randomWalkRate)
				{
					findRandomPt();
				}
			}
			else
			{
				if (character.isBlockStance)
				{
					character.toNormalStance();
				}
				character.moveTowards(target.transform.position);
				if (Random.Range(0, 100) < 3)
				{
					longRangeAttack();
				}
			}
		}
	}

	private void longRangeAttack()
	{
		if (target != null && character != null && Mathf.Abs(target.transform.position.z - character.gameObject.transform.position.z) < 3f && Mathf.Abs(target.transform.position.x - character.gameObject.transform.position.x) > 1f)
		{
			character.attack(5);
		}
	}

	private void findRandomPt()
	{
		if (!((float)Random.Range(0, 100) > randomWalkRate))
		{
			randomPosition = character.transform.position + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
			randomWalk = true;
		}
	}

	private void findTarget()
	{
		if (!isEverybodyInvolve)
		{
			target = GameObject.Find("hero");
			return;
		}
		GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
		float num = float.MaxValue;
		GameObject[] array2 = array;
		foreach (GameObject gameObject in array2)
		{
			if (gameObject != base.gameObject && !gameObject.GetComponent<Character>().isDead)
			{
				float num2 = Vector3.Distance(gameObject.transform.position, character.transform.position);
				if (num2 < num)
				{
					num = num2;
					target = gameObject;
				}
			}
		}
	}
}
