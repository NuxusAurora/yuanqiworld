# YHRS RuleResolver CLI

Python 3 标准库实现。规则位于 `Rules/`：从 `Rules/RULES.md` 开始，沿目标目录逐级寻找 `RULES.md`，按父到子加载；`--tag` 手工加入横向 Markdown 规则。

规则文件只解析 `## Rules` 下的 `- key: value`。子路径同名键覆盖父路径并记入冲突报告；Tag 默认只补充。同名 Tag 键如需覆盖，在 Tag 文件中写 `Override: yes` 和 `Reason: <非空原因>`。CLI 输出加载顺序、冲突和最终规则；`--json` 便于工具消费。

在新项目根目录运行：

```powershell
py -3 Tools/RuleResolver/rule_resolver.py --target Rules/Development
py -3 Tools/RuleResolver/rule_resolver.py --target Rules/Battle --tag Rules/Tags/Elements/YuanQi.md --json
py -3 -m unittest discover -s Tools/RuleResolver -p 'test_*.py' -v
```

`--output Design/EffectiveRules/example.md` 可同时保存结果。冲突报告是审查线索；需要人工判断的事实冲突不得仅依赖解析器的键优先级解决。
