package com.repertoireforge.engine;

import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;

/**
 * Runs Stockfish as a child process on Android.
 * Needed because System.Diagnostics.Process is not implemented in Unity's IL2CPP builds.
 * Used by StockFishController.cs.
 */
public class EngineProcess {
    private final Process process;
    private final OutputStream input;
    private final StringBuilder output = new StringBuilder();
    private volatile boolean stopped;

    public EngineProcess(String path) throws IOException {
        process = new ProcessBuilder(path).redirectErrorStream(true).start();
        input = process.getOutputStream();

        Thread reader = new Thread(this::readLoop, "EngineOutput");
        reader.setDaemon(true);
        reader.start();
    }

    private void readLoop() {
        try (BufferedReader r = new BufferedReader(
                new InputStreamReader(process.getInputStream(), StandardCharsets.UTF_8))) {
            String line;
            while ((line = r.readLine()) != null) append(line);
        } catch (IOException ignored) {
            // stream closed by stop()
        }
        if (stopped) return;
        try {
            append("engine exited " + process.waitFor());
        } catch (InterruptedException ignored) {
        }
    }

    private void append(String line) {
        synchronized (output) {
            output.append(line).append('\n');
        }
    }

    /** Returns everything the engine printed since the last call. */
    public String read() {
        synchronized (output) {
            String text = output.toString();
            output.setLength(0);
            return text;
        }
    }

    public void send(String command) {
        try {
            input.write((command + "\n").getBytes(StandardCharsets.UTF_8));
            input.flush();
        } catch (IOException ignored) {
            // engine already gone, readLoop reports it
        }
    }

    public void stop() {
        stopped = true;
        process.destroy();
    }
}
