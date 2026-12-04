美术替换说明
================

把预制体（Prefab）放进对应子目录，文件名必须是下面这些键名，大小写敏感。
没有对应文件的槽位会自动回落到占位方块，所以可以一个一个慢慢换。

尺寸不用管：ArtLibrary 会按包围盒自动缩放到目标高度，并把底面对齐地面。

目录 / 键名 / 建议高度
-------------------------
Player/Player.prefab	1.7m 高
Projectiles/Bullet.prefab	0.3m
Enemies/crawler.prefab	1.35m
Enemies/brute.prefab	1.35m
Enemies/spitter.prefab	1.35m
Enemies/bomber.prefab	1.35m
Enemies/wanderer.prefab	1.35m
Enemies/charger.prefab	1.35m
Enemies/splitter.prefab	1.35m
Enemies/turret.prefab	1.35m
Enemies/armored.prefab	1.35m
Enemies/boss.prefab	2.8m
Props/Altar.prefab	2.4m
Props/Spike.prefab	1.05m
Items/thorn.prefab	0.55m
Items/soulblade.prefab	0.55m
Items/rage_core.prefab	0.55m
Items/titan.prefab	0.55m
Items/trigger.prefab	0.55m
Items/autoloader.prefab	0.55m
Items/heart_plate.prefab	0.55m
Items/beast_heart.prefab	0.55m
Items/light_boots.prefab	0.55m
Items/gale_cloak.prefab	0.55m
Items/barrel.prefab	0.55m
Items/pierce_core.prefab	0.55m
Items/lucky_coin.prefab	0.55m
Items/dice.prefab	0.55m
Items/crown.prefab	0.55m
Items/pact.prefab	0.55m
Items/organic.prefab	0.55m
Items/twin_core.prefab	0.55m
Items/longbow.prefab	0.55m
Items/acid.prefab	0.55m
Items/iron_boots.prefab	0.55m
Items/dry_heart.prefab	0.55m
Items/glass_cannon.prefab	0.55m
Items/charm.prefab	0.55m
Items/gloves.prefab	0.55m
Items/bomb_pouch.prefab	0.55m
Items/hourglass.prefab	0.55m
Items/blink_stone.prefab	0.55m
Items/barrage.prefab	0.55m
Items/potion.prefab	0.55m
Items/big_potion.prefab	0.55m

FBX 变预制体：把模型拖进场景 → 调整朝向（正面朝 +Z）→ 拖回此目录成 Prefab → 删除场景里的实例。