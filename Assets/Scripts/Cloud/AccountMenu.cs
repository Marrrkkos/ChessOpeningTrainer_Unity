using UnityEngine;

// Account sheets, opened from the Profile page. Built like the other sheets in AppMenue.
public partial class AppMenue
{
    GameObject konto, kontoLoeschen;
    TMPro.TMP_Text kontoText;

    public void KontoOeffnen()
    {
        if (konto == null)
        {
            var s = Kopieren("AccountOverlay", "Account", 660);
            kontoText = s.text;
            s.eingabe.gameObject.SetActive(false);
            s.rechts.gameObject.SetActive(false);
            GanzeBreite(s.links);
            Beschriften(s.links, "Close");
            s.links.onClick.AddListener(() => konto.SetActive(false));
            Zeile(s, "Sign out", -236, () => { konto.SetActive(false); Cloud.instance.SignOut(); });
            Zeile(s, "Delete account", -356, () => { konto.SetActive(false); KontoLoeschenOeffnen(); });
            konto = s.huelle;
        }
        kontoText.text = Cloud.instance.Client.Email + "\n" + Lang.T("Your openings stay on this device after signing out.");
        konto.SetActive(true);
    }

    void KontoLoeschenOeffnen()
    {
        if (kontoLoeschen == null)
        {
            var s = Kopieren("DeleteAccountOverlay", "Delete account?", 460);
            s.text.text = Lang.T("Your account and everything in the cloud will be deleted. This cannot be undone. The openings on this device stay.");
            s.eingabe.gameObject.SetActive(false);
            Beschriften(s.links, "Cancel");
            Beschriften(s.rechts, "Delete");
            s.links.onClick.AddListener(() => kontoLoeschen.SetActive(false));
            s.rechts.onClick.AddListener(() => { kontoLoeschen.SetActive(false); Cloud.instance.StartCoroutine(Cloud.instance.DeleteAccount()); });
            kontoLoeschen = s.huelle;
        }
        kontoLoeschen.SetActive(true);
    }
}
