using UnityEngine;
using UnityEngine.UI;
using UnityStandardAssets.CrossPlatformInput;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
	[SerializeField]
	private Text text;

	[SerializeField]
	private Text resultText;

	public GameObject[] grounds;

	public static GameManager instance;

	public static GameMode gameMode;

	public static bool BloodColor;

	public static bool GroundDestroyer;

	[SerializeField]
	public GameObject lifeBarHero;

	[SerializeField]
	public GameObject lifeBarEnemy;

	private int wave = 1;

	public bool bwin;

	public bool blose;

	public Character winner;

	private int player1score;

	private int player2score;

	private float timeWinOrLose;

	private void Awake()
	{
		instance = this;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void Start()
	{
		spawnPlayer(1);
		if (gameMode == GameMode.Survive)
		{
			spawnEnemy(MainMenu.enemyNumber);
			wave = 1;
		}
		else if (gameMode == GameMode.LocalPVP)
		{
			spawnPlayer(2);
		}
	}

	private void spawnPlayer(int index)
	{
		GameObject[] array = GameObject.FindGameObjectsWithTag("Spawn");
		GameObject gameObject = (GameObject)Object.Instantiate(Resources.Load("pixel_single"), array[Random.Range(0, array.Length)].transform.position, Quaternion.Euler(0f, 0f, 0f));
		gameObject.GetComponent<CharacerAI>().enabled = false;
		gameObject.GetComponent<Character>().enabled = true;
		gameObject.GetComponent<CharacerAI>().isEverybodyInvolve = true;
		gameObject.GetComponent<Character>().isControllable = true;
		gameObject.GetComponent<Character>().setPlayerNo(index);
		if (index == 1)
		{
			gameObject.gameObject.name = "hero";
		}
	}

	private void spawnEnemy(int num)
	{
		GameObject[] array = GameObject.FindGameObjectsWithTag("Spawn");
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = (GameObject)Object.Instantiate(Resources.Load("pixel_single"), array[Random.Range(0, array.Length)].transform.position, Quaternion.Euler(0f, 0f, 0f));
			gameObject.GetComponent<CharacerAI>().attackRate = 2 + Random.Range(0, 60);
			gameObject.GetComponent<CharacerAI>().blockRate = 1 + Random.Range(0, 40);
			gameObject.GetComponent<CharacerAI>().dodgeRate = 2 + Random.Range(0, 50);
			gameObject.GetComponent<CharacerAI>().randomWalkRate = 5 + Random.Range(0, 30);
			gameObject.GetComponent<CharacerAI>().enabled = true;
			gameObject.GetComponent<Character>().enabled = true;
			gameObject.GetComponent<CharacerAI>().isEverybodyInvolve = MainMenu.isEverybodyEnvolved;
			gameObject.GetComponent<Character>().isControllable = false;
		}
	}

	private void OnDestroy()
	{
		if (instance == this)
		{
			instance = null;
		}
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void Update()
	{
		if (CrossPlatformInputManager.GetButtonDown("Reset"))
		{
			Time.timeScale = 1f;
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
		}
		if (CrossPlatformInputManager.GetButtonDown("Quit"))
		{
			Time.timeScale = 1f;
			SceneManager.LoadScene("Main");
		}
		if (gameMode == GameMode.Survive)
		{
			if (bwin || blose)
			{
				if (timeWinOrLose > 1f)
				{
					if (bwin)
					{
						resultText.text = "<color=#" + GameObject.Find("hero").GetComponent<Character>().getColor()
							.ToString() + "C8>YOU WIN!</color>";
					}
					if (blose)
					{
						resultText.text = "<color=#FF0000C8>YOU LOSE!</color>";
					}
					if (resultText.fontSize > 130)
					{
						resultText.fontSize -= (int)(Time.deltaTime * 1000f);
					}
				}
				timeWinOrLose += Time.deltaTime;
				if (bwin && timeWinOrLose > 5f)
				{
					bwin = false;
					wave++;
					resultText.text = string.Empty;
					spawnEnemy(MainMenu.enemyNumber + wave - 1);
					GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
					GameObject[] array2 = array;
					foreach (GameObject gameObject in array2)
					{
						if ((bool)gameObject.GetComponent<Character>() && gameObject.GetComponent<Character>().playerNo == 1)
						{
							gameObject.GetComponent<Character>().hp += 50f;
						}
					}
					timeWinOrLose = 0f;
				}
			}
			this.text.text = "Wave:" + wave;
			if (bwin)
			{
				Text obj = this.text;
				string text = obj.text;
				obj.text = text + "\n Next wave coming in " + (int)(5f - timeWinOrLose) + "s";
			}
			if (blose)
			{
				this.text.text += "\n Press R to restart.";
			}
		}
		else
		{
			if (gameMode != GameMode.LocalPVP)
			{
				return;
			}
			if (bwin)
			{
				if (timeWinOrLose > 1f)
				{
					if (winner == null)
					{
						resultText.text = "Draw!";
					}
					else
					{
						resultText.text = "<color=#" + winner.getColor().ToString() + "C8>Player " + winner.playerNo + " WIN!</color>";
					}
					if (resultText.fontSize > 130)
					{
						resultText.fontSize -= (int)(Time.deltaTime * 1000f);
					}
				}
				timeWinOrLose += Time.deltaTime;
				if (bwin && timeWinOrLose > 3f)
				{
					bwin = false;
					resultText.text = string.Empty;
					if (winner == null)
					{
						spawnPlayer(2);
						spawnPlayer(1);
					}
					else
					{
						if (winner.playerNo == 1)
						{
							spawnPlayer(2);
							player1score++;
						}
						else if (winner.playerNo == 2)
						{
							spawnPlayer(1);
							player2score++;
						}
						GameObject[] array3 = GameObject.FindGameObjectsWithTag("Player");
						GameObject[] array4 = array3;
						foreach (GameObject gameObject2 in array4)
						{
							if ((bool)gameObject2.GetComponent<Character>() && !gameObject2.GetComponent<Character>().isDead && gameObject2.GetComponent<Character>().playerNo == winner.playerNo)
							{
								gameObject2.GetComponent<Character>().hp += 25f;
							}
						}
					}
					timeWinOrLose = 0f;
					winner = null;
				}
			}
			this.text.text = "Player1 " + player1score + " : Player2 " + player2score;
			if (bwin)
			{
				Text obj2 = this.text;
				string text = obj2.text;
				obj2.text = text + "\n New Round Start in " + (int)(3f - timeWinOrLose) + "s";
			}
		}
	}

	public void win(Character win)
	{
		if (!blose)
		{
			bwin = true;
			winner = win;
			resultText.fontSize = 400;
		}
	}

	public void lose()
	{
		if (!blose)
		{
			blose = true;
			bwin = false;
			resultText.fontSize = 400;
		}
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Time.timeScale = 1f;
	}
}
