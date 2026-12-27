package com.repertoireforge.files;

import android.app.Activity;
import android.app.Fragment;
import android.content.ContentResolver;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;

/**
 * Saves and opens a text file through Android's own file dialog.
 * The user picks the place there, e.g. Google Drive or the phone itself, so the app needs no login and no permission.
 * Used by AppMenue.cs, which polls takeResult().
 */
@SuppressWarnings("deprecation")
public class FilePicker extends Fragment {
    private static final int SAVE = 1;
    private static final int OPEN = 2;
    private static final int MAX_BYTES = 20 * 1024 * 1024;

    private static String textToSave;
    private static volatile String result;

    public static void save(Activity activity, String fileName, String text) {
        textToSave = text;
        Intent intent = new Intent(Intent.ACTION_CREATE_DOCUMENT);
        intent.setType("application/octet-stream");   // keeps the .pgn ending
        intent.putExtra(Intent.EXTRA_TITLE, fileName);
        start(activity, intent, SAVE);
    }

    public static void open(Activity activity) {
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.setType("*/*");   // there is no common type for .pgn
        start(activity, intent, OPEN);
    }

    /** null = still open, "cancel", "error ...", or "ok" followed by the text of the opened file. */
    public static String takeResult() {
        String r = result;
        if (r != null) result = null;
        return r;
    }

    private static void start(Activity activity, Intent intent, int request) {
        result = null;
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        activity.runOnUiThread(() -> {
            try {
                FilePicker picker = new FilePicker();
                activity.getFragmentManager().beginTransaction().add(picker, "FilePicker").commitAllowingStateLoss();
                activity.getFragmentManager().executePendingTransactions();
                picker.startActivityForResult(intent, request);
            } catch (RuntimeException e) {
                result = "error " + e.getMessage();
            }
        });
    }

    @Override
    public void onCreate(Bundle state) {
        super.onCreate(state);
        setRetainInstance(true);
    }

    @Override
    public void onActivityResult(int request, int code, Intent data) {
        Uri uri = data == null ? null : data.getData();
        ContentResolver files = getActivity().getContentResolver();
        getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
        if (code != Activity.RESULT_OK || uri == null) {
            result = "cancel";
            return;
        }
        // own thread: Google Drive may have to load the file first
        new Thread(() -> {
            try {
                result = request == SAVE ? write(files, uri) : read(files, uri);
            } catch (IOException | RuntimeException e) {
                result = "error " + e.getMessage();
            }
        }, "FilePicker").start();
    }

    private static String write(ContentResolver files, Uri uri) throws IOException {
        if (textToSave == null) throw new IOException("nothing to save");
        try (OutputStream out = files.openOutputStream(uri, "wt")) {
            if (out == null) throw new IOException("file not available");
            out.write(textToSave.getBytes(StandardCharsets.UTF_8));
        }
        textToSave = null;
        return "ok";
    }

    private static String read(ContentResolver files, Uri uri) throws IOException {
        try (InputStream in = files.openInputStream(uri)) {
            if (in == null) throw new IOException("file not available");
            ByteArrayOutputStream bytes = new ByteArrayOutputStream();
            byte[] part = new byte[8192];
            int n;
            while ((n = in.read(part)) != -1) {
                bytes.write(part, 0, n);
                if (bytes.size() > MAX_BYTES) throw new IOException("file too large");
            }
            return "ok" + new String(bytes.toByteArray(), StandardCharsets.UTF_8);
        }
    }
}
