using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
	[SerializeField]
	private Toggle gdgd;

	[SerializeField]
	private InputField enemyNumberIF;

	[SerializeField]
	private Toggle gd;

	[SerializeField]
	private Toggle bc;

	public static bool isEverybodyEnvolved;

	public static int enemyNumber;

	public void Quit()
	{
		Application.Quit();
	}

	public void playSingle()
	{
		isEverybodyEnvolved = gdgd.isOn;
		enemyNumber = int.Parse(enemyNumberIF.text);
		GameManager.gameMode = GameMode.Survive;
		GameManager.GroundDestroyer = gd.isOn;
		GameManager.BloodColor = bc.isOn;
		SceneManager.LoadScene("Single Level1");
	}

	public void playVS()
	{
		GameManager.GroundDestroyer = gd.isOn;
		GameManager.gameMode = GameMode.LocalPVP;
		SceneManager.LoadScene("Single Level1");
	}
}
