How do I make a report when something is wrong?

1. Switch on **Enable** in the category DebugLog.
2. Play until the problem happens again.
3. Close the game and send the file `BepInEx/LogOutput.log` together with a description: what you did, what you expected, what happened, and whether you were alone, host, or on a server.

The console command `kyperf report` writes the last half hour into a file, with numbers only.

Every minute the log also gets one line with the usual and the longest frames and what each part of the mod did. Switch the debug log off again afterwards, because it costs some FPS.
