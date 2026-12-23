using UnityEngine;

public class FadeEffect : MonoBehaviour
{
	public float myTime = 5f;

	private float timeElapsed;

	public SpriteRenderer sprite;

	public float speedMulti;

	private Vector3 speed;

	private void Start()
	{
		timeElapsed = myTime;
		speed = new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 5f), 0f);
		speed *= speedMulti;
	}

	private void Update()
	{
		base.transform.position += speed * Time.deltaTime;
		sprite.color = new Color(sprite.color.r, sprite.color.b, sprite.color.g, timeElapsed / myTime);
		timeElapsed -= Time.deltaTime;
		if (timeElapsed < 0f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
