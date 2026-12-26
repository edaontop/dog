# Desktop Dog

A pixel-art retriever puppy that lives on your Windows desktop. He walks along the taskbar, naps, plays on his own and fetches what you throw.

<img src="images/dog.gif" alt="The dog walking, wagging his tail, carrying a ball and stretching" width="256">

<img src="images/poses.png" alt="Twelve of the dog's poses" width="640">

## Run it

1. Download this repository (**Code** → **Download ZIP**) and unzip it.
2. Double-click **`Start Dog.bat`**.

The script builds `Dog.exe` with the C# compiler that already ships with Windows, so there is nothing to install. His icon sits by the clock.

## What you can do

| Action | What happens |
| --- | --- |
| Click him | He shows a heart and wags |
| Click him many times quickly | He runs around the screen |
| Drag and let go | Carry him somewhere, or throw him |
| Right-click him or the tray icon | Opens the menu |
| `Ctrl+Alt+B` | Throw a ball from the cursor |
| `Ctrl+Alt+K` | Throw a stick |
| `Ctrl+Alt+F` | Throw a frisbee, which he can catch in the air |
| `Ctrl+Alt+P` | Give a treat |
| `Ctrl+Alt+J` | Call him over |
| `Ctrl+Alt+H` | Hide or show him |

He brings toys back to the cursor, and you can pick one up with the mouse and throw it again.

He stays out of the way: rest the cursor on him and he moves aside, he sleeps when you are away, and he hides during full-screen games and video.

The menu also has **Size** and **Start with Windows**, which is off until you turn it on.

## How the code is laid out

| File | What is in it |
| --- | --- |
| `src/Program.cs` | Start-up and error log |
| `src/Dog.cs` | Settings, state, the main loop and drawing |
| `src/Dog.Behaviour.cs` | What he does on his own |
| `src/Dog.Mouse.cs` | Petting, carrying, throwing and the cursor |
| `src/Dog.Fetch.cs` | Chasing a toy and bringing it back |
| `src/Dog.Menu.cs` | Menu, hotkeys and hiding |
| `src/Dog.Sprites.cs` | Loading the animations |
| `src/Item.cs` | Ball, stick and frisbee |
| `src/LayeredForm.cs` | The transparent window |
| `src/Native.cs`, `src/Mouse.cs`, `src/Act.cs` | Windows calls, the cursor and a single action |

Each animation in `Sprites` is one horizontal strip of square frames. Replace a strip to change how he looks.

## Uninstall

Turn off **Start with Windows**, quit him from the menu and delete the folder. His size setting is kept in the registry under `HKEY_CURRENT_USER\Software\Dog`.
