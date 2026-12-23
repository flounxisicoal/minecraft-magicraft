# magicraft — 《魔法工艺》Minecraft 1.21.2 NeoForge 移植

把国产 roguelike 游戏《魔法工艺》(Magicraft) 的核心系统移植到 Minecraft 1.21.2 / NeoForge。

## 内容

- **法术系统**（`src/main/java/com/magicraft/spell/`）：400+ 法术定义、行为分发、被动修正、法杖交叉组合。
- **法杖系统**（`src/main/java/com/magicraft/wand/`）：槽位编码、装配界面、魔力消耗、手持 3D 渲染。
- **遗物系统**（`src/main/java/com/magicraft/relic/`）：拾取、堆叠、战斗钩子、宝箱掉落。
- **怪物与召唤物**（`src/main/java/com/magicraft/mob/`、`entity/`）：原型/形态数据驱动生成、7 族召唤物（头骨/手/光柱/魔典/精灵/巢/泡泡）。
- **地牢维度**（`src/main/java/com/magicraft/dim/`）：按章节主题的程序化地牢生成与裂隙传送门。
- **审计工具**（根目录 `*Audit.java`）：6 个内建审计任务，`gradle run*Audit` 可直接跑数据完整性检查。

## 构建

```bash
gradle build --init-script mirror.gradle      # 国内镜像
gradle runClient                              # 启动客户端
```

产物：`build/libs/magicraft-1.0.0.jar`

> 构建需要 JDK 21 与 NeoForge ModDevGradle 插件；`mirror.gradle` 指向国内可达的
> neoforged.forgecdn.net / aliyun 镜像，直连 `services.gradle.org` 会断流。

## 工具链（`_tools/`）

| 文件 | 用途 |
|---|---|
| `gen/GenTextures.java` | 生成法术/法杖/怪物贴图与图集 |
| `gen/RigPreview.java` | 把实体 rig 烘焙结果导出成 PNG 预览 |
| `gen/shot_diff.py` | baseline 差分测量游戏内截图的实体剪影（宽高/占比/剖面） |
| `gen/sweep_kinds.ps1` | 7 族召唤物自动截图 sweep |
| `dump_*.py` | 从原作资源提取配置/预制体/颜色表 |

`_tools/` 里的 Python 脚本需要 `_tools/.venv`（UnityPy、Pillow），该 venv 不入库。

## 说明

本仓库只包含**代码与自产资产**。从原作提取的贴图、预制体、配置等第三方版权素材
（`_gamedata/`、`_origunit/`、`_origicon/`、`_icons/`）不入版本库，仅在本地用于对照分析。

《魔法工艺》(Magicraft) 版权归其原作者所有；本项目为学习与技术验证用途的独立实现。
