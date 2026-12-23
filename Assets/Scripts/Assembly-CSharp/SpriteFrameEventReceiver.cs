using UnityEngine;

public class SpriteFrameEventReceiver : MonoBehaviour
{
	public Character myCharacter;

	public bool isAttack;

	public void AttackHitTest(int index)
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.AttackHitTest(index);
		}
	}

	public void AttackToNextStart()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.AttackToNextStart();
		}
	}

	public void JumpEnd()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.JumpEnd();
		}
	}

	public void AttackMove(float speed = 0f)
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.AttackMove(speed);
		}
	}

	public void jumpByVal(float val)
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.jumpByVal(val);
		}
	}

	public void HitKnockBack()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.HitKnockBack();
		}
	}

	public void AttackRecoverEnd()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.AttackRecoverEnd();
		}
	}

	public void JustHitEnd()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.JustHitEnd();
		}
	}

	public void CleanHitObjects()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.CleanHitObjects();
		}
	}

	public void Flip()
	{
		myCharacter.Flip();
	}

	public void disableAABB()
	{
		myCharacter.disableAABB();
	}

	public void enableAABB()
	{
		myCharacter.enableAABB();
	}

	public void HitEnd()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.HitEnd();
		}
	}

	public void RecoveryEnd()
	{
		myCharacter.RecoverEnd();
	}

	public void JustBlockEnd()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.JustBlockEnd();
		}
	}

	public void CannotKnockDown()
	{
		if (!myCharacter.GetComponent<Character>().isDummy)
		{
			myCharacter.CannotKnockDown();
		}
	}

	public void playSlashSound()
	{
		myCharacter.playSlashSound();
	}

	public void playSlashSound1()
	{
		myCharacter.playSlashSound1();
	}

	public void playFootStep()
	{
		myCharacter.playFootStep();
	}

	public void playJump()
	{
		myCharacter.playJump();
	}
}
