using System.IO;
using System.Xml;
using UnityEditor.Android;

/// <summary>
/// Nach der Anmeldung im Browser ruft Android die App über die Adresse com.markusrau.repertoireforge://auth wieder auf.
/// Dafür muss die Adresse im Manifest bei der Start-Activity stehen. Das wird hier beim Bauen eingetragen,
/// aber nur, wenn CloudConfig ausgefüllt ist.
/// </summary>
public class CloudAndroidBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        if (CloudConfig.Enabled) AddRedirect(Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml"));
    }

    public static void AddRedirect(string manifestPath)
    {
        const string android = "http://schemas.android.com/apk/res/android";
        string scheme = CloudConfig.AppRedirect.Split(':')[0], host = CloudConfig.AppRedirect.Split('/')[2];

        var xml = new XmlDocument { PreserveWhitespace = true };
        xml.Load(manifestPath);
        var names = new XmlNamespaceManager(xml.NameTable);
        names.AddNamespace("android", android);
        if (xml.SelectSingleNode($"//data[@android:scheme='{scheme}']", names) != null) return;

        var activity = xml.SelectSingleNode("//activity[intent-filter/category[@android:name='android.intent.category.LAUNCHER']]", names) as XmlElement;
        if (activity == null) throw new System.Exception("CloudAndroidBuild: no launcher activity in " + manifestPath);

        XmlElement Element(XmlElement parent, string name, params string[] values)
        {
            XmlElement element = xml.CreateElement(name);
            for (int i = 0; i < values.Length; i += 2) element.SetAttribute(values[i], android, values[i + 1]);
            parent.AppendChild(element);
            return element;
        }
        XmlElement filter = Element(activity, "intent-filter");
        Element(filter, "action", "name", "android.intent.action.VIEW");
        Element(filter, "category", "name", "android.intent.category.DEFAULT");
        Element(filter, "category", "name", "android.intent.category.BROWSABLE");
        Element(filter, "data", "scheme", scheme, "host", host);
        xml.Save(manifestPath);
    }
}
