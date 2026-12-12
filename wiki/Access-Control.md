# Access Control

An **Access Control** decides who can control the player: load URLs, pause, skip and so on.

Create one from the player's **Security & Access Control** section (press **+**) or from
**GameObject > VideoRBI > Components > Access Control** (or **GameObject > CommonRBI > Access Control**).

## Who has access

| Option | Who it allows |
|---|---|
| Allow Instance Owner | The player who created the instance. |
| Allow Master | The instance master. **Restrict Master If Owner Present** turns this off while the owner is there. |
| Allow First Join | The first player to join. **Restrict First Join If Owner Present** works like the master option. |
| Allow Whitelist | Names in **User Whitelist**, plus any **Whitelist Sources** (such as a list loaded from the web). |
| Allow Anyone | Everyone. |

**Enforce** off gives everyone access without changing the rules above. **Access Handlers** are custom rules checked
first; each can allow, deny or pass.

## On the player

| Option | What it does |
|---|---|
| Enforce Ownership Transfer | Refuses to hand the player to someone without access. |
| Reclaim Ownership | If someone without access ends up controlling it, a player with access takes it back. |
| Strict Sync | Throws away changes from someone without access. Players can fall out of step if nobody with access is in the instance, so only use it where you need it. |
