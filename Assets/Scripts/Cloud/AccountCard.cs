using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Account card at the bottom of the Profile page. Hidden as long as CloudConfig is empty.
public class AccountCard : MonoBehaviour
{
    public GameObject card;
    public TMP_Text title;
    public TMP_Text status;
    public Button button;
    public TMP_Text buttonText;
    public ProfilePage profilePage;

    private void Awake() { button.onClick.AddListener(Tap); }

    private void OnEnable()
    {
        Cloud.Changed += Show;
        Lang.Changed += Show;
        Show();
    }
    private void OnDisable() { Cloud.Changed -= Show; Lang.Changed -= Show; }

    private void Show()
    {
        card.SetActive(Cloud.instance != null);
        if (Cloud.instance == null) return;

        bool signedIn = Cloud.instance.Client.SignedIn;
        title.text = Lang.T(signedIn ? "Signed in" : "Your openings on every device");
        status.text = Lang.T(Cloud.instance.StatusText != "" ? Cloud.instance.StatusText
                    : signedIn ? "Your openings are saved in the cloud" : "Saved on this device only");
        buttonText.text = Lang.T(signedIn ? "Account" : "Sign in with Google");
        profilePage.Show();   // values may come from another device
    }

    private void Tap()
    {
        if (Cloud.instance.Client.SignedIn) AppMenue.instance.KontoOeffnen();
        else Cloud.instance.SignIn();
    }
}
