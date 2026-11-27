# Pomodoro Shop

[简体中文](README.md) · English

A floating Windows Pomodoro timer with a personal reward shop. Set a price for each second of focus, then spend your earnings on rewards you create or badges you can wear on the timer.

![Three badges on the floating timer](docs/shop-en.png)

**[Download PomodoroShop.exe](https://github.com/jk-eric/pomodoro-shop/releases/latest/download/PomodoroShop.exe)** and double-click it to start. Your wallet stays on this PC. You decide how to fulfil your rewards.

## Run a session

Open **Settings** to choose the number of rounds, focus length, short and long breaks, and income per second. At $0.10 per second, 25 minutes of focus earns $150. Breaks and pauses earn nothing. Start each stage manually. The final focus round ends the session and shows its totals. If you close the app during a running stage, it counts up to that stage’s deadline.

Drag the clock to move the widget or drag its edges to resize it. Right-click for **Restore default size**, **Always on top** or **Finish session early**.

## Stock the shop

- Create a reward or badge with a name, price and optional image. Rewards can be redeemed repeatedly. Badges are purchased once, and you can wear up to three at a time.
- Take an item off sale and relist it later. You can delete rewards and custom badges. The three built-in badges can be taken off sale. Purchase history keeps the original item name and price.
- **Settings → Factory reset** clears the wallet, purchase history, session progress, custom items and imported images after confirmation. Your wallet file is `%LOCALAPPDATA%\PomodoroShop\account.xml`.

## Language and currency

Under **Settings**, choose **System default**, **简体中文** or **English**, then pick **CNY (¥)** or **USD ($)** independently. A Chinese Windows display language selects Chinese in system mode. Other display languages select English.

New wallets use CNY when the Windows regional format uses yuan and USD elsewhere. Upgrading keeps an existing wallet in CNY. If you switch units yourself, balances, prices and rates keep the same numeric values. For example, ¥150 becomes $150. No exchange rate is applied.

## Build

On Windows with the .NET Framework 4.x C# compiler installed, run `.\build.ps1` from the repository directory. To name the executable in English, run `.\build.ps1 -OutputFile PomodoroShop.exe`.
