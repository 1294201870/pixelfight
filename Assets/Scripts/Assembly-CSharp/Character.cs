using System.Collections;
using UnityEngine;
using UnityStandardAssets.CrossPlatformInput;

public class Character : MonoBehaviour
{
	private const float k_GroundedRadius = 0.42f;

	private const float k_CeilingRadius = 0.01f;

	[SerializeField]
	private Transform attackBox1;

	[SerializeField]
	private Transform attackBox2;

	[SerializeField]
	private Transform attackBox3;

	[SerializeField]
	private Transform hitBox1;

	[SerializeField]
	private Transform hitBox2;

	[SerializeField]
	private GameObject SelfMark;

	[SerializeField]
	private SpriteRenderer sprite;

	[SerializeField]
	private SpriteRenderer sprite2;

	public bool isControllable = true;

	private float m_MaxSpeed = 20f;

	[SerializeField]
	private LayerMask m_WhatIsGround;

	public Transform m_GroundCheck;

	private bool m_Grounded;

	private Transform m_CeilingCheck;

	private Rigidbody m_Rigidbody;

	public bool m_FacingRight = true;

	public Animator animator;

	public GameObject shadow;

	private bool nextAttack;

	private bool reachNextAttackFrame;

	public int playerNo;

	private BoxData attackBox;

	private BoxData[] attackBoxes;

	private BoxData[] hitBoxes;

	public float knockBackSpeed;

	public float launchSpeed;

	private AttackData[] attacks;

	private bool isHitFreeze;

	private Vector3 tempSpeedHitFreeze;

	private float hitFreezeTime;

	private GameObject SunLightDirection;

	private int blockMax = 3;

	private int currentBlock;

	private float blockLast;

	private float groundTime;

	private float ySpeedBeforeHitGround;

	private float speedBeforeHitGround;

	private float attackHold;

	private float attackTimeElapsed;

	private bool invisible;

	[SerializeField]
	private AudioSource soundSlash;

	[SerializeField]
	private AudioSource soundSlash1;

	[SerializeField]
	private AudioSource soundFootstep;

	[SerializeField]
	private AudioSource soundJump;

	private ArrayList hitObjects = new ArrayList();

	private Vector3 AICheckPt = Vector3.zero;

	[SerializeField]
	private GameObject AABB;

	private Vector3 gravity = new Vector3(0f, -50f, 0f);

	private float cannotKnockDown;

	private int airSlashCount;

	public bool isMulti;

	public bool isServer;

	private bool killedByCounterAttack;

	public bool isDummy;

	private float attackSpeed;

	public int dead;

	public int maxHP;

	public float hp;

	public float hurtHp;

	private float redPause;

	public BoxData hitBox
	{
		get
		{
			if (isState("Land") || isDead)
			{
				return hitBoxes[1];
			}
			return hitBoxes[0];
		}
	}

	public bool isGround
	{
		get
		{
			return m_Grounded;
		}
	}

	public bool isBlockStance
	{
		get
		{
			return animator.GetFloat("BlockingTime") > 0f;
		}
	}

	public bool isDead
	{
		get
		{
			return hp <= 0f;
		}
	}

	private void Start()
	{
		maxHP = 200;
		hp = 200f;
		hurtHp = 200f;
		FollowThesePlayers.instance.RenewPlayerInfo();
		m_Rigidbody = GetComponent<Rigidbody>();
		SunLightDirection = GameObject.Find("SunDirection");
		if (isControllable)
		{
			base.gameObject.GetComponent<CharacerAI>().enabled = false;
			if (GameManager.gameMode == GameMode.Survive)
			{
				GameManager.instance.lifeBarHero.GetComponent<LifeBar>().target = this;
			}
		}
		else
		{
			Object.Destroy(SelfMark);
			m_MaxSpeed *= 0.5f;
		}
		attackBoxes = new BoxData[3];
		attackBoxes[0] = new BoxData();
		attackBoxes[0].init(attackBox1, this);
		attackBoxes[1] = new BoxData();
		attackBoxes[1].init(attackBox2, this);
		attackBoxes[2] = new BoxData();
		attackBoxes[2].init(attackBox3, this);
		hitBoxes = new BoxData[2];
		hitBoxes[0] = new BoxData();
		hitBoxes[0].init(hitBox1, this);
		hitBoxes[1] = new BoxData();
		hitBoxes[1].init(hitBox2, this);
		Object.Destroy(attackBox1.gameObject);
		Object.Destroy(attackBox2.gameObject);
		Object.Destroy(attackBox3.gameObject);
		Object.Destroy(hitBox1.gameObject);
		Object.Destroy(hitBox2.gameObject);
		attacks = new AttackData[14];
		attacks[0] = new AttackData();
		attacks[1] = new AttackData();
		attacks[2] = new AttackData();
		attacks[3] = new AttackData();
		attacks[0].knockBack = 30f;
		attacks[1].knockBack = 10f;
		attacks[2].knockBack = 3f;
		attacks[3].knockBack = 25f;
		attacks[2].launchSpeed = 12f;
		attacks[3].launchSpeed = 12f;
		attacks[0].hitFreeze = 0.06f;
		attacks[1].hitFreeze = 0.03f;
		attacks[2].hitFreeze = 0.05f;
		attacks[3].hitFreeze = 0.12f;
		attacks[0].myHitFreeze = 0.06f;
		attacks[1].myHitFreeze = 0.03f;
		attacks[2].myHitFreeze = 0.05f;
		attacks[3].myHitFreeze = 0.12f;
		attacks[0].dmg = 18;
		attacks[1].dmg = 20;
		attacks[2].dmg = 10;
		attacks[3].dmg = 40;
		attacks[4] = new AttackData();
		attacks[5] = new AttackData();
		attacks[4].knockBack = 10f;
		attacks[5].knockBack = 5f;
		attacks[4].launchSpeed = 0f;
		attacks[5].launchSpeed = 21f;
		attacks[4].hitFreeze = 0.1f;
		attacks[5].hitFreeze = 0.2f;
		attacks[4].myHitFreeze = 0.1f;
		attacks[5].myHitFreeze = 0.2f;
		attacks[4].attackBoxIndex = 2;
		attacks[5].attackBoxIndex = 2;
		attacks[4].dmg = 10;
		attacks[5].dmg = 12;
		attacks[6] = new AttackData();
		attacks[7] = new AttackData();
		attacks[8] = new AttackData();
		attacks[6].knockBack = 0f;
		attacks[7].knockBack = 0f;
		attacks[8].knockBack = 20f;
		attacks[6].launchSpeed = -20f;
		attacks[7].launchSpeed = 0f;
		attacks[8].launchSpeed = 15f;
		attacks[6].hitFreeze = 0.15f;
		attacks[7].hitFreeze = 0f;
		attacks[8].hitFreeze = 0.12f;
		attacks[6].myHitFreeze = 0.15f;
		attacks[7].myHitFreeze = 0f;
		attacks[8].myHitFreeze = 0.12f;
		attacks[6].dmg = 10;
		attacks[7].dmg = 10;
		attacks[8].dmg = 30;
		attacks[9] = new AttackData();
		attacks[9].knockBack = 5f;
		attacks[9].launchSpeed = 15f;
		attacks[9].hitFreeze = 0.12f;
		attacks[9].myHitFreeze = 0.12f;
		attacks[9].attackBoxIndex = 1;
		attacks[9].dmg = 12;
		attacks[10] = new AttackData();
		attacks[10].knockBack = 5f;
		attacks[10].launchSpeed = 14f;
		attacks[10].hitFreeze = 0.05f;
		attacks[10].myHitFreeze = 0.05f;
		attacks[10].dmg = 10;
		attacks[11] = new AttackData();
		attacks[11].knockBack = 25f;
		attacks[11].launchSpeed = 0f;
		attacks[11].hitFreeze = 0.5f;
		attacks[11].myHitFreeze = 0.1f;
		attacks[11].dmg = 0;
		attacks[12] = new AttackData();
		attacks[12].knockBack = 25f;
		attacks[12].launchSpeed = 12f;
		attacks[12].hitFreeze = 0.12f;
		attacks[12].myHitFreeze = 0.12f;
		attacks[12].dmg = 25;
		attacks[13] = new AttackData();
		attacks[13].knockBack = 0f;
		attacks[13].launchSpeed = 0f;
		attacks[13].hitFreeze = 1f;
		attacks[13].myHitFreeze = 0.05f;
		attacks[13].dmg = 200;
		float g = Random.Range(0.2f, 1f);
		float r = Random.Range(0.2f, 1f);
		float b = Random.Range(0.2f, 1f);
		sprite.color = new Color(r, g, b);
	}

	public void IAmDummy()
	{
		isDummy = true;
		m_Rigidbody.isKinematic = true;
		isControllable = false;
		base.gameObject.GetComponent<CharacerAI>().enabled = false;
		Object.Destroy(SelfMark);
	}

	public bool isState(string val)
	{
		return animator.GetCurrentAnimatorStateInfo(0).IsName(val);
	}

	public bool isStateTag(string val)
	{
		return animator.GetCurrentAnimatorStateInfo(0).IsTag(val);
	}

	private void FixedUpdate()
	{
		if (isHitFreeze)
		{
			m_Rigidbody.velocity = Vector3.zero;
		}
		else
		{
			if (isDummy)
			{
				return;
			}
			m_Grounded = false;
			Collider[] array = Physics.OverlapSphere(m_GroundCheck.position, 0.42f, m_WhatIsGround);
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].gameObject != base.gameObject)
				{
					m_Grounded = true;
					groundTime += Time.deltaTime;
					airSlashCount = 0;
					break;
				}
			}
			if (!m_Grounded)
			{
				ySpeedBeforeHitGround = Mathf.Max(ySpeedBeforeHitGround, 0f - m_Rigidbody.velocity.y);
				speedBeforeHitGround = Mathf.Max(speedBeforeHitGround, m_Rigidbody.velocity.magnitude);
			}
			if (!m_Grounded)
			{
				groundTime = 0f;
			}
			animator.SetBool("Ground", m_Grounded);
			if (isControllable && !isDead)
			{
				float axis = CrossPlatformInputManager.GetAxis("Horizontal" + CtrNoString());
				float axis2 = CrossPlatformInputManager.GetAxis("Vertical" + CtrNoString());
				Move(axis, axis2);
			}
			if (!isHitFreeze)
			{
				if (m_Grounded)
				{
					m_Rigidbody.velocity = new Vector3(m_Rigidbody.velocity.x * 0.5f, m_Rigidbody.velocity.y, m_Rigidbody.velocity.z * 0.5f);
					m_Rigidbody.velocity += 5f * gravity * Time.deltaTime;
				}
				else
				{
					m_Rigidbody.velocity += gravity * Time.deltaTime;
				}
			}
			animator.SetFloat("VerticalSpeed", m_Rigidbody.velocity.y);
		}
	}

	private void LateUpdate()
	{
		if (isDummy)
		{
			drawShadow();
		}
		else
		{
			drawShadow();
		}
	}

	private void ghostingEffect(bool red = false)
	{
		GameObject gameObject = ((!red) ? ((GameObject)Object.Instantiate(Resources.Load("GhostingEffectA"), base.transform.position + Vector3.forward * 0.08f, base.transform.rotation)) : ((GameObject)Object.Instantiate(Resources.Load("GhostingEffectRED"), base.transform.position + Vector3.forward * 0.08f, base.transform.rotation)));
		gameObject.GetComponent<SpriteRenderer>().sprite = sprite.sprite;
		gameObject.GetComponent<SpriteRenderer>().color = sprite.color;
		gameObject.transform.localScale = 10f * base.transform.localScale;
	}

	public Color getColor()
	{
		return sprite.color;
	}

	private void Update()
	{
		if (base.transform.position.y < -100f)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		sprite2.sprite = sprite.sprite;
		if (isDummy)
		{
			if (!isHitFreeze)
			{
				return;
			}
			hitFreezeTime -= Time.deltaTime;
			if (hitFreezeTime < 0f)
			{
				hitFreezeEnd();
				if (isStateTag("hit"))
				{
					HitKnockBack();
				}
			}
			return;
		}
		if (base.transform.position.y < -0f)
		{
			if (animator.GetBool("IsDead"))
			{
				return;
			}
			hp -= Time.deltaTime * 30f;
			if (hp < 0f)
			{
				Die();
				return;
			}
		}
		if (base.transform.position.y < -3f)
		{
			if (!animator.GetBool("IsDead"))
			{
				hit(5f, 5f, 0);
				Die();
			}
			return;
		}
		if (currentBlock > 0)
		{
			blockLast += Time.deltaTime;
			if (blockLast > 5f)
			{
				blockLast = 0f;
				currentBlock--;
			}
		}
		if (animator.GetBool("JustHit"))
		{
			redPause = 1f;
		}
		if (redPause > 0f)
		{
			redPause -= Time.deltaTime;
		}
		else
		{
			hurtHp += (hp - hurtHp) * 5f * Time.deltaTime;
		}
		if (isHitFreeze)
		{
			hitFreezeTime -= Time.deltaTime;
			if (hitFreezeTime < 0f)
			{
				hitFreezeEnd();
				if (isStateTag("hit"))
				{
					HitKnockBack();
				}
			}
			return;
		}
		if (cannotKnockDown > 0f)
		{
			cannotKnockDown -= Time.deltaTime;
		}
		if (killedByCounterAttack && !isStateTag("attack") && !animator.GetBool("IsHit") && hp <= 0f)
		{
			Die();
			return;
		}
		if ((speedBeforeHitGround > 20f || ySpeedBeforeHitGround > 30f) && m_Grounded)
		{
			if (!isState("Dodge"))
			{
				if (speedBeforeHitGround > 20f && isStateTag("hit"))
				{
					digAHole(base.transform.position + Vector3.up, 1f + speedBeforeHitGround * 0.02f, base.transform.position);
				}
				else if (ySpeedBeforeHitGround > 30f && isAttacking())
				{
					digAHole(base.transform.position + Vector3.up * 5f, 5f + ySpeedBeforeHitGround * 0.02f, base.transform.position);
				}
			}
			ySpeedBeforeHitGround = 0f;
			speedBeforeHitGround = 0f;
		}
		if (animator.GetBool("IsHit"))
		{
			if (!m_Grounded)
			{
				m_Rigidbody.velocity = new Vector3((!m_FacingRight) ? knockBackSpeed : (0f - knockBackSpeed), m_Rigidbody.velocity.y, 0f);
			}
			if (!isDead)
			{
				if (isControllable)
				{
					if (CrossPlatformInputManager.GetButtonDown("Jump" + CtrNoString()))
					{
						HitEnd();
						animator.SetBool("recover", true);
						m_Rigidbody.velocity = new Vector3((!m_FacingRight) ? 5f : (-5f), 5f, 0f);
					}
				}
				else if (!m_Grounded && Random.Range(0, 100) < 1)
				{
					HitEnd();
					animator.SetBool("recover", true);
					m_Rigidbody.velocity = new Vector3((!m_FacingRight) ? 5f : (-5f), 5f, 0f);
				}
			}
			drawShadow();
		}
		else
		{
			if (isDead)
			{
				return;
			}
			if (animator.GetBool("recover"))
			{
				ghostingEffect(true);
				if (animator.GetBool("StartAttack"))
				{
					animator.SetBool("StartAttack", false);
				}
				if (animator.GetBool("NextAttack"))
				{
					animator.SetBool("NextAttack", false);
				}
				drawShadow();
				if (m_Grounded)
				{
					RecoverEnd();
				}
				return;
			}
			Vector3 velocity = m_Rigidbody.velocity;
			if (!animator.GetBool("IsSliding") && getHorizontalSpeedQ() > 0f && !animator.GetBool("IsRunning"))
			{
				animator.SetBool("IsSliding", true);
			}
			if (animator.GetBool("IsSliding"))
			{
				if (velocity.sqrMagnitude <= 1f)
				{
					animator.SetBool("IsSliding", false);
				}
				if ((velocity.x < 0f && m_FacingRight) || (velocity.x > 0f && !m_FacingRight))
				{
					animator.SetBool("IsSliding", false);
				}
				else if (animator.GetBool("IsRunning"))
				{
					animator.SetBool("IsSliding", false);
				}
			}
			if (isStateTag("attack"))
			{
				attackTimeElapsed += Time.deltaTime;
				if (animator.GetBool("StartAttack"))
				{
					animator.SetBool("StartAttack", false);
				}
				if (animator.GetBool("NextAttack"))
				{
					animator.SetBool("NextAttack", false);
				}
				if (animator.GetBool("isCounterAttack"))
				{
					animator.SetBool("isCounterAttack", false);
				}
				if (isControllable)
				{
					if (CrossPlatformInputManager.GetButtonDown("Slash" + CtrNoString()) || CrossPlatformInputManager.GetButtonDown("Kick" + CtrNoString()))
					{
						nextAttack = true;
					}
				}
				else if (!isDummy)
				{
					nextAttack = true;
				}
				if (nextAttack && reachNextAttackFrame)
				{
					reachNextAttackFrame = false;
					nextAttack = false;
					animator.SetBool("NextAttack", true);
					CleanHitObjects();
					if (isControllable)
					{
						FlipToInputDierction();
					}
				}
			}
			else
			{
				attackTimeElapsed = 0f;
			}
			if (isStateTag("attack") || isState("Dodge"))
			{
				Vector3 direction = Vector3.right * attackSpeed * Time.deltaTime;
				RaycastHit raycastHit = default(RaycastHit);
				if (!Physics.Raycast(base.transform.position + Vector3.up * 0.1f, direction, direction.magnitude + 0.5f))
				{
					base.transform.position += Vector3.right * attackSpeed * Time.deltaTime;
				}
			}
			if (isControllable)
			{
				if (!isAttacking())
				{
					if (CrossPlatformInputManager.GetButton("Defense" + CtrNoString()))
					{
						animator.SetFloat("BlockingTime", animator.GetFloat("BlockingTime") + Time.deltaTime);
					}
					else
					{
						toNormalStance();
					}
				}
				else
				{
					toNormalStance();
				}
				if (isAttacking() && m_Grounded && CrossPlatformInputManager.GetButton("Slash" + CtrNoString()) && animator.GetInteger("ComboType") != 5)
				{
					attackHold += Time.deltaTime;
					if (attackHold > 0.55f)
					{
						attack(5);
					}
				}
				else
				{
					attackHold = 0f;
				}
				if (!isStateTag("attack") && CrossPlatformInputManager.GetButtonDown("Wave" + CtrNoString()))
				{
					// Direct ranged wave for human players, same move the AI calls directly via attack(5).
					// Grounded-only to match the original long-press J follow-up route.
					if (m_Grounded && !animator.GetBool("IsJump"))
					{
						attack(5);
					}
				}
				else if (!isStateTag("attack") && (CrossPlatformInputManager.GetButtonDown("Slash" + CtrNoString()) || CrossPlatformInputManager.GetButtonDown("Kick" + CtrNoString())))
				{
					if (isBlockStance)
					{
						if (m_Grounded)
						{
							attack(3);
						}
					}
					else if (CrossPlatformInputManager.GetButtonDown("Kick" + CtrNoString()))
					{
						attack(1);
					}
					else if (!m_Grounded && CrossPlatformInputManager.GetAxisRaw("Horizontal" + CtrNoString()) != 0f)
					{
						if (airSlashCount < 3)
						{
							airSlashCount++;
							attack(3);
						}
					}
					else
					{
						attack(0);
					}
				}
				else if (!isStateTag("attack") && m_Grounded && !animator.GetBool("IsJump") && CrossPlatformInputManager.GetButtonDown("Jump" + CtrNoString()))
				{
					animator.SetBool("IsJump", true);
					drawShadow();
				}
				else
				{
					float axisRaw = CrossPlatformInputManager.GetAxisRaw("Horizontal" + CtrNoString());
					float axisRaw2 = CrossPlatformInputManager.GetAxisRaw("Vertical" + CtrNoString());
					if (!isStateTag("attack") && (axisRaw != 0f || axisRaw2 != 0f))
					{
						animator.SetBool("IsRunning", true);
					}
					else
					{
						animator.SetBool("IsRunning", false);
					}
				}
			}
			else
			{
				if (!isAvailable() || !(AICheckPt != Vector3.zero))
				{
					return;
				}
				Vector3 direction2 = AICheckPt - base.transform.position;
				Vector2 vector = new Vector2(direction2.x, direction2.z);
				if (vector.sqrMagnitude < 0.5f)
				{
					AICheckPt = Vector3.zero;
					animator.SetBool("IsRunning", false);
					return;
				}
				vector.Normalize();
				vector *= 3f;
				animator.SetBool("IsRunning", true);
				if (isBlockStance)
				{
					Move(vector.x, vector.y);
				}
				else
				{
					Move(vector.x, vector.y);
				}
				RaycastHit raycastHit2 = default(RaycastHit);
				if (Physics.Raycast(base.transform.position + Vector3.up * 0.5f, direction2, 1f))
				{
					jump();
				}
			}
		}
	}

	private void drawShadow()
	{
		RaycastHit hitInfo = default(RaycastHit);
		if (Physics.Raycast(base.transform.position + Vector3.up * 0.05f, SunLightDirection.transform.position, out hitInfo, 100f))
		{
			shadow.transform.position = base.transform.position + SunLightDirection.transform.position * hitInfo.distance + Vector3.up * 0.08f;
		}
		else
		{
			shadow.transform.position = base.transform.position + SunLightDirection.transform.position * 1000f;
		}
	}

	private float getHorizontalSpeedQ()
	{
		return m_Rigidbody.velocity.x * m_Rigidbody.velocity.x + m_Rigidbody.velocity.z * m_Rigidbody.velocity.z;
	}

	public void Move(float moveH, float moveV)
	{
		if ((moveH != 0f || moveV != 0f) && !isStateTag("attack") && !isStateTag("hit"))
		{
			if (isBlockStance)
			{
				m_Rigidbody.velocity = new Vector3(moveH * m_MaxSpeed * 0.3f, m_Rigidbody.velocity.y, moveV * m_MaxSpeed * 0.3f);
				if ((moveH > 0f && !m_FacingRight) || (moveH < 0f && m_FacingRight))
				{
					animator.SetFloat("WalkingBackward", 1f);
				}
				else
				{
					animator.SetFloat("WalkingBackward", 0f);
				}
			}
			else if (!m_Grounded)
			{
				if (isControllable)
				{
					m_Rigidbody.velocity = new Vector3(moveH * m_MaxSpeed * 0.5f, m_Rigidbody.velocity.y, moveV * m_MaxSpeed * 0.5f);
				}
				else
				{
					m_Rigidbody.velocity = new Vector3(moveH * m_MaxSpeed * 0.2f, m_Rigidbody.velocity.y, moveV * m_MaxSpeed * 0.2f);
				}
			}
			else
			{
				m_Rigidbody.velocity = new Vector3(moveH * m_MaxSpeed, m_Rigidbody.velocity.y, moveV * m_MaxSpeed);
			}
			Vector3 direction = new Vector3(moveH, 0f, moveV);
			RaycastHit raycastHit = default(RaycastHit);
			if (Physics.Raycast(base.transform.position + Vector3.up * 0.2f, direction, 0.4f))
			{
				m_Rigidbody.velocity *= 0.5f;
			}
		}
		if (m_Grounded && !isBlockStance)
		{
			if (moveH > 0f && !m_FacingRight && !animator.GetBool("IsSliding") && !isStateTag("attack") && !isStateTag("hit"))
			{
				Flip();
			}
			else if (moveH < 0f && m_FacingRight && !animator.GetBool("IsSliding") && !isStateTag("attack") && !isStateTag("hit"))
			{
				Flip();
			}
		}
	}

	public void FaceToTarget(Vector3 target)
	{
		if (!isStateTag("attack") && !isStateTag("hit") && ((base.transform.position.x > target.x && m_FacingRight) || (base.transform.position.x < target.x && !m_FacingRight)))
		{
			Flip();
		}
	}

	public void FlipToInputDierction()
	{
		float axisRaw = CrossPlatformInputManager.GetAxisRaw("Horizontal" + CtrNoString());
		if ((axisRaw > 0f && !m_FacingRight) || (axisRaw < 0f && m_FacingRight))
		{
			Flip();
		}
	}

	public void Flip()
	{
		m_FacingRight = !m_FacingRight;
		Vector3 localScale = base.transform.localScale;
		localScale.x *= -1f;
		base.transform.localScale = localScale;
	}

	public void jumpByVal(float speed)
	{
		if ((m_Grounded || !isAvailable()) && !isState("Dodge"))
		{
			base.transform.position += Vector3.up * speed * 0.01f;
			m_Rigidbody.velocity = new Vector3(m_Rigidbody.velocity.x, speed, m_Rigidbody.velocity.z);
		}
	}

	public void playSlashSound()
	{
		soundSlash1.Play();
	}

	public void playSlashSound1()
	{
		soundSlash.Play();
	}

	public void playFootStep()
	{
		soundFootstep.Play();
	}

	public void playJump()
	{
		soundJump.Play();
	}

	public void AttackHitTest(int index)
	{
		if (invisible)
		{
			ghostingEffect(true);
		}
		else
		{
			ghostingEffect();
		}
		if (isDummy)
		{
			return;
		}
		if (index == -1)
		{
			Object.Instantiate(Resources.Load("wave"), base.transform.position + ((!m_FacingRight) ? (-2f * Vector3.right) : (2f * Vector3.right)), Quaternion.Euler(0f, (!m_FacingRight) ? 180f : 0f, 0f));
			return;
		}
		FollowThesePlayers.instance.shake(6, (float)attacks[index].dmg * 0.4f);
		attackBox = attackBoxes[attacks[index].attackBoxIndex];
		GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
		GameObject[] array2 = array;
		foreach (GameObject gameObject in array2)
		{
			if (gameObject == base.gameObject || !gameObject.GetComponent<Character>())
			{
				continue;
			}
			Character component = gameObject.GetComponent<Character>();
			if (!attackBox.hitTest(component.hitBox))
			{
				continue;
			}
			bool flag = false;
			foreach (GameObject hitObject in hitObjects)
			{
				if (hitObject == gameObject)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				hitObjects.Add(gameObject);
				if (!component.isDead && component.m_FacingRight == m_FacingRight)
				{
					component.Flip();
				}
				float num = attacks[index].hitFreeze;
				float num2 = attacks[index].myHitFreeze;
				if (!component.isState("Dodge"))
				{
					if (component.isJustBlock() || component.isCounterAttack())
					{
						num2 = 0.6f;
						num = 0.1f;
						Object.Instantiate(Resources.Load("JustBlock"), attackBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
					}
					else
					{
						component.hit(attacks[index].knockBack, attacks[index].launchSpeed, attacks[index].dmg);
						if (component.isBlockStance && component.m_Grounded)
						{
							num += 0.05f;
							num2 += 0.05f;
							Object.Instantiate(Resources.Load("Flare 1"), attackBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
							digAHole(component.transform.position + Vector3.up * 1.8f, 2f, component.transform.position);
						}
						else
						{
							Object.Instantiate(Resources.Load("Flare"), attackBox.getHitMidPoint(component.hitBox) - Vector3.forward * 0.4f, Quaternion.Euler(0f, 0f, 0f));
						}
					}
				}
				hitFreeze(num2);
				if (component.isJustBlock())
				{
					component.hitFreeze(num);
				}
				else
				{
					component.hitFreeze(num);
				}
				FollowThesePlayers.instance.shake(6, attacks[index].dmg);
				FollowThesePlayers.instance.RandomZoomIn(0.1f * (float)attacks[index].dmg);
                // 联机功能已禁用
                /*
                if (isMulti && !isDummy)
                {
                    GetComponent<CharacterData>()
                        .CallCmdTellServerWhoWasHit(
                            component.name,
                            attacks[index].knockBack,
                            attacks[index].launchSpeed,
                            attacks[index].dmg
                        );
                }
                */
            }
            if (isState("KickAir2"))
			{
				animator.SetInteger("ComboType", 2);
			}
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

	private void digAHole(Vector3 center, float R, Vector3 boomPos)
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
				mesh.RecalculateBounds();
				gameObject.GetComponent<MeshCollider>().sharedMesh = mesh;
				gameObject.GetComponent<MeshCollider>().convex = true;
				Object.Instantiate(Resources.Load("Boom"), boomPos, Quaternion.Euler(0f, 0f, 0f));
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

	public void hitFreeze(float hitFreezeTime)
	{
		if (!isHitFreeze && !isDead)
		{
			isHitFreeze = true;
			this.hitFreezeTime = hitFreezeTime;
			animator.speed = 0f;
			tempSpeedHitFreeze = m_Rigidbody.velocity;
			m_Rigidbody.velocity = Vector3.zero;
		}
	}

	private void hitFreezeEnd()
	{
		isHitFreeze = false;
		if (killedByCounterAttack)
		{
			animator.speed = 0.5f;
		}
		else
		{
			animator.speed = 1f;
		}
		if (!isStateTag("hit"))
		{
			m_Rigidbody.velocity = tempSpeedHitFreeze;
		}
	}

	public void Die()
	{
		hp = 0f;
		animator.SetBool("IsDead", true);
		animator.SetBool("IsHit", true);
		animator.SetBool("JustHit", true);
		animator.SetBool("IsJump", false);
		animator.SetBool("recover", false);
		checkIfWin();
		if (isControllable && GameManager.gameMode == GameMode.LocalPVP)
		{
			Object.Destroy(SelfMark);
		}
		isControllable = false;
	}

	private void checkIfWin()
	{
		GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
		if (GameManager.gameMode == GameMode.LocalPVP && GameManager.instance.bwin)
		{
			int num = 0;
			GameObject[] array2 = array;
			foreach (GameObject gameObject in array2)
			{
				if ((bool)gameObject.GetComponent<Character>() && gameObject.GetComponent<Character>().hp <= 0f)
				{
					num++;
				}
			}
			if (num == array.Length)
			{
				GameManager.instance.win(null);
				return;
			}
		}
		if (isControllable && GameManager.gameMode == GameMode.Survive)
		{
			if (!GameManager.instance.blose)
			{
				FollowThesePlayers.instance.startRotate(base.gameObject);
			}
			GameManager.instance.lose();
		}
		else
		{
			if (GameManager.instance.bwin || GameManager.instance.blose)
			{
				return;
			}
			Character win = null;
			if (GameManager.gameMode == GameMode.Survive)
			{
				GameObject[] array3 = array;
				foreach (GameObject gameObject2 in array3)
				{
					if ((bool)gameObject2.GetComponent<Character>() && !gameObject2.GetComponent<Character>().isControllable && gameObject2.GetComponent<Character>().hp > 0f)
					{
						return;
					}
				}
			}
			else if (GameManager.gameMode == GameMode.LocalPVP)
			{
				int num2 = array.Length;
				int num3 = 0;
				GameObject[] array4 = array;
				foreach (GameObject gameObject3 in array4)
				{
					if ((bool)gameObject3.GetComponent<Character>())
					{
						if (gameObject3.GetComponent<Character>().hp <= 0f)
						{
							num3++;
						}
						else
						{
							win = gameObject3.GetComponent<Character>();
						}
					}
				}
				if (num3 < num2 - 1)
				{
					return;
				}
			}
			GameManager.instance.win(win);
			FollowThesePlayers.instance.startRotate(base.gameObject);
		}
	}

	public void hit(float kb, float ls, int dmg)
	{
		if (isDummy || invisible)
		{
			return;
		}
		if (!isControllable && hp > 0f)
		{
			GameManager.instance.lifeBarEnemy.GetComponent<LifeBar>().target = this;
		}
		if (dmg == 200)
		{
			killedByCounterAttack = true;
			hp = 0f;
			hitFreezeTime = 0.2f;
			GameObject gameObject = (GameObject)Object.Instantiate(Resources.Load("PixelBlood"), hitBox.getHitMidPoint(hitBox), Quaternion.Euler(270f, 0f, 0f));
			if (!GameManager.BloodColor)
			{
				gameObject.GetComponent<ParticleSystemRenderer>().material.color = sprite.color;
			}
			GameObject gameObject2 = (GameObject)Object.Instantiate(Resources.Load("PixelBloodA"), hitBox.getHitMidPoint(hitBox), Quaternion.Euler(270f, 0f, 0f));
			gameObject2.transform.parent = base.gameObject.transform;
			if (!GameManager.BloodColor)
			{
				gameObject2.GetComponent<ParticleSystemRenderer>().material.color = sprite.color;
			}
			checkIfWin();
			return;
		}
		if (currentBlock > blockMax)
		{
			currentBlock = 0;
			animator.SetFloat("BlockingTime", 0f);
		}
		if (isBlockStance && m_Grounded)
		{
			ls = 0f;
			currentBlock++;
			if (ls > 0f)
			{
				currentBlock++;
			}
			if (ls > 0f)
			{
				currentBlock++;
			}
		}
		else
		{
			GameObject gameObject3 = (GameObject)Object.Instantiate(Resources.Load("PixelBlood"), hitBox.getHitMidPoint(hitBox), Quaternion.Euler(270f, 0f, 0f));
			if (!GameManager.BloodColor)
			{
				gameObject3.GetComponent<ParticleSystemRenderer>().material.color = sprite.color;
			}
			GameObject gameObject4 = (GameObject)Object.Instantiate(Resources.Load("PixelBloodA"), hitBox.getHitMidPoint(hitBox), Quaternion.Euler(270f, 0f, 0f));
			gameObject4.transform.parent = base.gameObject.transform;
			if (!GameManager.BloodColor)
			{
				gameObject4.GetComponent<ParticleSystemRenderer>().material.color = sprite.color;
			}
			if (animator.GetBool("IsDead"))
			{
				return;
			}
			hp -= dmg;
			if (hp <= 0f)
			{
				Die();
			}
		}
		if (isState("Dodge") || (isBlockStance && m_Grounded))
		{
			ls = 0f;
			kb = 0f;
		}
		isHitFreeze = false;
		animator.speed = 1f;
		if (cannotKnockDown > 0f && hp > 0f)
		{
			knockBackSpeed = 0f;
			launchSpeed = 0f;
			return;
		}
		AttackRecoverEnd();
		knockBackSpeed = kb;
		launchSpeed = ls;
		animator.SetBool("IsHit", true);
		animator.SetBool("JustHit", true);
		animator.SetBool("IsJump", false);
		animator.SetBool("recover", false);
		if (ls != 0f)
		{
			animator.SetBool("IsHitLaunch", true);
		}
		else if (m_Grounded)
		{
			animator.SetBool("IsHitLaunch", false);
		}
		else
		{
			animator.SetBool("IsHitLaunch", true);
		}
	}

	public void HitKnockBack()
	{
		m_Rigidbody.velocity = new Vector3((!m_FacingRight) ? knockBackSpeed : (0f - knockBackSpeed), launchSpeed, 0f);
	}

	public void JumpEnd()
	{
		animator.SetBool("IsJump", false);
	}

	public void AttackToNextStart()
	{
		reachNextAttackFrame = true;
	}

	public void RecoverEnd()
	{
		animator.SetBool("recover", false);
	}

	public void AttackMove(float speed)
	{
		attackSpeed = ((!m_FacingRight) ? (0f - speed) : speed);
	}

	public void AttackRecoverEnd()
	{
		if (!isDummy)
		{
			animator.SetBool("StartAttack", false);
			animator.SetBool("IsAttack", false);
			animator.SetBool("NextAttack", false);
			animator.SetBool("IsRunning", false);
			animator.SetBool("IsSliding", false);
			animator.SetBool("JustBlock", false);
			reachNextAttackFrame = false;
			nextAttack = false;
		}
		invisible = false;
		CleanHitObjects();
		enableAABB();
	}

	public void CleanHitObjects()
	{
		hitObjects = new ArrayList();
	}

	public void JustHitEnd()
	{
		animator.SetBool("JustHit", false);
	}

	public void HitEnd()
	{
		animator.SetBool("IsHit", false);
		animator.SetBool("IsHitLaunch", false);
		knockBackSpeed = 0f;
		launchSpeed = 0f;
	}

	public void JustBlockEnd()
	{
		animator.SetBool("JustBlock", false);
	}

	public void disableAABB()
	{
		AABB.SetActive(false);
	}

	public void enableAABB()
	{
		AABB.SetActive(true);
	}

	public void jump()
	{
		animator.SetBool("IsJump", true);
		drawShadow();
	}

	public void dodge()
	{
		if (isState("Idle") && isStateTag("BlockWalk"))
		{
			dodge2();
		}
	}

	public void dodgeForAI()
	{
		if (!isStateTag("hit") && (isState("Idle") || isStateTag("BlockWalk")))
		{
			dodge2();
		}
	}

	public void dodge2()
	{
		toBlockStance();
		animator.SetBool("IsJump", true);
		animator.SetBool("IsAttack", true);
		drawShadow();
	}

	public void toBlockStance()
	{
		animator.SetFloat("BlockingTime", 5f);
	}

	public void toNormalStance()
	{
		animator.SetFloat("BlockingTime", 0f);
	}

	public void moveTowards(Vector3 pt)
	{
		AICheckPt = pt;
		if (pt.x > 24f)
		{
			AICheckPt = new Vector3(24f, pt.y, pt.z);
		}
		else if (pt.x < -24f)
		{
			AICheckPt = new Vector3(-24f, pt.y, pt.z);
		}
	}

	public void stop()
	{
		AICheckPt = Vector3.zero;
		AttackRecoverEnd();
		HitEnd();
	}

	public void attack(int type)
	{
		if ((!animator.GetBool("IsJump") || !(groundTime > 0f)) && !animator.GetBool("StartAttack"))
		{
			animator.SetInteger("ComboType", type);
			animator.SetBool("StartAttack", true);
			animator.SetBool("IsAttack", true);
			animator.SetBool("NextAttack", false);
			animator.SetBool("IsRunning", false);
			animator.SetBool("IsSliding", false);
			animator.SetBool("IsJump", false);
			toNormalStance();
			nextAttack = false;
			reachNextAttackFrame = false;
			m_Rigidbody.velocity = new Vector3(0f, 0f, 0f);
			attackSpeed = 0f;
			if (isControllable)
			{
				FlipToInputDierction();
			}
			drawShadow();
		}
	}

	public bool isAvailable()
	{
		return !isStateTag("attack") && !isStateTag("hit");
	}

	public bool isCounterAttack()
	{
		bool result = false;
		if (isAttacking() && attackTimeElapsed < 0.1f && animator.GetCurrentAnimatorClipInfo(0)[0].clip.name == "C1combo1-1")
		{
			animator.SetBool("isCounterAttack", true);
			result = true;
			invisible = true;
		}
		else
		{
			animator.SetBool("isCounterAttack", false);
		}
		return result;
	}

	public bool isJustBlock()
	{
		bool result = false;
		if (isBlockStance && animator.GetFloat("BlockingTime") < 0.1f)
		{
			animator.SetBool("JustBlock", true);
			result = true;
			CannotKnockDown();
			animator.SetBool("IsAttack", true);
			animator.SetBool("NextAttack", false);
			animator.SetBool("IsRunning", false);
			animator.SetBool("IsSliding", false);
			animator.SetBool("IsJump", false);
		}
		else
		{
			animator.SetBool("JustBlock", false);
		}
		return result;
	}

	public void CannotKnockDown()
	{
		cannotKnockDown = 2f;
	}

	public bool isAttacking()
	{
		return isStateTag("attack");
	}

	private string CtrNoString()
	{
		if (playerNo == 1)
		{
			return string.Empty;
		}
		return "2";
	}

	public void setPlayerNo(int no)
	{
		playerNo = no;
		if (no == 2)
		{
			SelfMark.GetComponent<SpriteRenderer>().color = Color.blue;
			GameManager.instance.lifeBarEnemy.GetComponent<LifeBar>().target = this;
		}
		else
		{
			SelfMark.GetComponent<SpriteRenderer>().color = Color.yellow;
			GameManager.instance.lifeBarHero.GetComponent<LifeBar>().target = this;
		}
	}
}
