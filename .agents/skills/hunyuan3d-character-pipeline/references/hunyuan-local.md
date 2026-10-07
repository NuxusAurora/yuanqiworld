# 本机多视图生成与跨项目调用

需要生成或重生成部件时读取。这里记录本机 Hunyuan3D-2.0 整合包的已检查接口，迁移机器或更新服务后重新核对。没有服务时先完成参考和制作契约，说明工具缺口。

## 服务与输入

- 本机入口：`D:/tool/hunyuan3d/启动多视图.bat`；运行目录：`D:/tool/hunyuan3d/Hunyuan3D2_WinPortable/`。
- 常用 URL：`http://127.0.0.1:8080/`，历史制作曾独立使用 8081；端口不是模型能力保证。
- 核对 `launcher_config.json`、启动参数与 `/config`：`--mv`、纹理模型路径、未禁用纹理、可见 MultiView Tab、Front/Back/Left/Right 输入和可用带纹理按钮。四个标签存在还不够，单图模式可能保留隐藏组件。
- 满足需求的服务直接复用。切换模式先确认使用者，不终止其他任务服务；独立实例检查端口/GPU 资源，按当前启动器方式运行，记录本任务拥有的进程。
- 2.0 缓存在运行目录下 `Hunyuan3D-2/gradio_cache/<run-id>/`。复制采用的白模、带纹理 GLB 与参数到目标项目。

本机 `gradio_app.py` 的 `_gen_shape` 用多个视角生成几何，MV 贴图阶段采用 Front。四联图拆成单图，核对 Front 朝向；重点看背面贴图、左右错位、细小配件和纹理拉伸。纹理画出的手指/配件不等于真实几何。镜像单件时核对绕序、法线、权重侧别和不对称标志。

## 可配置助手

下列 `SKILL_DIR`、`CHARACTER_DIR`、`TASK_CACHE` 替换成实际目录，按环境规则使用 shell 前缀；本机要求 `rtk proxy`。探测只读取服务，不启动或提交任务：

```powershell
python SKILL_DIR/scripts/generate_parts.py --probe http://127.0.0.1:8080
```

复制 [../assets/character-manifest.example.json](../assets/character-manifest.example.json) 为角色目录的 `character-manifest.json`，修改 asset_id、部件、图片路径、URL、参数。`asset_root` 相对清单目录，输入与输出限定在该根目录。身高/骨架/动画契约另存项目制作记录。

模板的五件、seed 和参数来自本机 Turbo 案例：5 steps、guidance 5、octree 256、num_chunks 8000。按实际模型/显存/品质调整，这不是通用最佳配置。

`expected_shape_model` 用当前模型标识填写，助手核对生成统计中的 shapegen；换模型也会使旧回执失效。不同服务不提供该字段时可省略，但需另行核实来源。

```powershell
# 只检查目标输入与恢复回执。
python SKILL_DIR/scripts/generate_parts.py --manifest CHARACTER_DIR/character-manifest.json --parts head --plan

# 用户要求制作时执行该部件生成，随后进入 Blender 绑定。
python SKILL_DIR/scripts/generate_parts.py --manifest CHARACTER_DIR/character-manifest.json --parts head --generate --client-cache TASK_CACHE/gradio
```

计划/探测只需 Python 标准库；生成需要 `gradio_client`，优先复用已装工具环境，缺失时在目标任务环境安装合适版本，不永久更改整合包。`--client-cache` 必须位于角色资产根目录外的任务独立目录。

每生成一件便绑定并保存阶段源，再生成下一件。省略 `--parts` 时助手按清单串行生成全部部件，适合只要网格初稿的任务；助手不自动生成骨架或执行 Blender。

助手针对已检查的 `/generation_all` 13 输入/5 输出接口：caption、image、四个 mv_image、steps、guidance_scale、seed、octree_resolution、check_box_rembg、num_chunks、randomize_seed。调用 `Client.predict(..., api_name='/generation_all')` 返回 white_path、textured_path、viewer_html、stats、actual_seed。

更新版本先查实际 `gradio_app.py` 或 `Client.view_api()`。助手检查 Tab、按钮、组件和输入/输出数量；参数语义仍以服务为准。签名不同则适配接口或使用当前网页，沿用源与参数记录规范。

## 恢复与源保护

- 回执保存输入哈希、参数、service、实际 seed、stats、两份 GLB 哈希和耗时，状态标为“源已生成，绑定与视觉检查待完成”。
- 恢复比较输入、参数、URL 和输出哈希，一致才跳过。只看到回执文件不代表可用；同一 URL 切换模型后也需核对模型来源，或使用新输出版本。
- 输出目录必须为空或具有完整一致回执。半成品、输入/参数不同、输出被修改则停止并指出位置；新建版本，不自动删除旧成果。
- 请求中断/结果未知时检查服务任务和缓存再恢复，不盲目重复提交。输出目录中的 `.generation-pending.json` 标记一次尚未取得完整回执的请求；确认已无运行任务并保存可恢复结果后，由操作者处理该标记。
- 单 GPU 按资源规则串行。生成 GLB 的网格/材质/嵌入图像结构检查不证明美术质量或纹理推理必定成功。

维护生成助手时运行 `python SKILL_DIR/scripts/test_generate_parts.py` 做离线回归；可用 `CHARACTER_PIPELINE_TEST_CACHE` 指定任务专属临时父目录。测试用模拟服务/结果，不调用真实 GPU，也不验证角色美术或骨架。
