using UnityEngine;

public class BoxData
{
	public float x;

	public float y;

	public float z;

	public float forwardOffset;

	public float heightOffset;

	public Character parent;

	private float top
	{
		get
		{
			return parent.transform.position.y + y + heightOffset;
		}
	}

	private float bottom
	{
		get
		{
			return parent.transform.position.y + heightOffset;
		}
	}

	private float left
	{
		get
		{
			return parent.transform.position.x - x * 0.5f + ((!parent.m_FacingRight) ? (0f - forwardOffset) : forwardOffset);
		}
	}

	private float right
	{
		get
		{
			return parent.transform.position.x + x * 0.5f + ((!parent.m_FacingRight) ? (0f - forwardOffset) : forwardOffset);
		}
	}

	private float inner
	{
		get
		{
			return parent.transform.position.z + z * 0.5f;
		}
	}

	private float outter
	{
		get
		{
			return parent.transform.position.z - z * 0.5f;
		}
	}

	public void init(Transform box, Character parent)
	{
		x = box.lossyScale.x;
		y = box.lossyScale.y;
		z = box.lossyScale.z;
		forwardOffset = box.localPosition.x;
		heightOffset = box.localPosition.y;
		this.parent = parent;
	}

	public Vector3 getHitMidPoint(BoxData other)
	{
		return new Vector3(0.5f * (parent.transform.position.x + ((!parent.m_FacingRight) ? (0f - forwardOffset) : forwardOffset) + other.parent.transform.position.x + ((!parent.m_FacingRight) ? (0f - other.forwardOffset) : other.forwardOffset)), 0.5f * (parent.transform.position.y + heightOffset + other.parent.transform.position.y + other.heightOffset), 0.5f * (parent.transform.position.z + other.parent.transform.position.z));
	}

	public bool hitTest(BoxData other)
	{
		if (top < other.bottom)
		{
			return false;
		}
		if (other.top < bottom)
		{
			return false;
		}
		if (right < other.left)
		{
			return false;
		}
		if (other.right < left)
		{
			return false;
		}
		if (outter > other.inner)
		{
			return false;
		}
		if (other.outter > inner)
		{
			return false;
		}
		return true;
	}
}
