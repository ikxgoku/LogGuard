# Which sign-in needs a closer look?

[Español](ES.md) · [Back to LogGuard](../../README.md)

**A five-minute exercise for a security class or a first log review.** Use only the built-in fictional events. No one needs a real account, an admin login or access to a school or work computer.

![Five failures, one sign-in. Six fictional attempts from 192.0.2.15 for the demo account end in a success.](LogGuard-EN.png)

## 1. Make a prediction

At 10:03:45 UTC the fifth password attempt fails. At 10:04:10 the same source signs in to the same account. Before you open LogGuard, write down one harmless explanation and one reason to investigate.

## 2. Compare three cases

[Download and extract the web ZIP](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Web-0.3.1.zip). Open **LogGuard-EN.html → Open PC Security → View example**. Type each address into **Source**. When events match, open **View events** to check the timeline.

| Filter | Find the evidence |
| --- | --- |
| `192.0.2.15` | How many seconds pass between the last failure and the success? |
| `198.51.100.8` | Whose account was used for the successful sign-ins? |
| `203.0.113.77` | What can you conclude when this address has no matching events? |

<details><summary>Reveal the answers</summary>

- **25 seconds**. Account `demo` has five failures and a matching success. The alert is high. The user could have remembered the password, or someone else could have signed in.
- **omar**. The failures are for `luz`. A success for `luz` comes from a different address ending in `.9`. The alert for `.8` stays medium. Compare the [original records](../../samples/mixed.log).
- **Only that the loaded data has no matching events**. A gap in the records is possible. Check the time range and coverage.

</details>

## 3. Decide what to check

Compare your prediction with a partner. What could you ask the account owner without requesting a password? Which authorized logs or session details would help you decide?

[Download the exercise graphic](LogGuard-EN.png) · [Suggest clearer wording with fictional data](https://github.com/ikxgoku/LogGuard/issues/new/choose)
