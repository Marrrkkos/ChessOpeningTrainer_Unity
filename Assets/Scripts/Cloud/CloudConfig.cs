// Access to the Supabase project (see Werkzeuge/supabase/ANLEITUNG.md).
// Both values are public and may be in the app: the database only gives every user their own rows.
// Never put the secret key here.
// Empty = no account, no sync, nothing of it is visible in the app.
public static class CloudConfig
{
    public const string Url = "https://urcnynsbuitgzgnvubky.supabase.co"; // https://xxxx.supabase.co
    public const string PublishableKey = "sb_publishable_KKUdbyLxHxMrFaE3JdR6ow_pX_OFLRv"; // sb_publishable_...

    // Where the browser returns to after the sign-in. Both have to be in the redirect list of Supabase.
    public const string AppRedirect = "com.markusrau.repertoireforge://auth";
    public const string PcRedirect = "http://localhost:54017/";

    public static bool Enabled => Url != "" && PublishableKey != "";
}
