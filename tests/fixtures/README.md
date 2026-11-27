# Test Fixtures

测试图纸（.dwg）**不随仓库分发**——fixtures 含私有数据，且二进制图纸不适合版本管理。

## D4Harness / 真机验收用户

`tests/D4Harness/Program.cs` 引用 `u1-test.dwg`（测试用图）。运行前请自行准备：

1. 打开 AutoCAD 新建一张空白图，画少量实体（LINE/CIRCLE 即可）
2. 保存为 `tests/fixtures/u1-test.dwg`
3. 其余 *.dwg 按验收场景自行准备（acceptance/b-chain/m5-batch 等）

## 单元测试

`EnvelopeRoundTripTests` 引用的 `test.dwg` 为路径占位——该测试在文件缺失时自动跳过。

## 历史说明

2026-11-27 前 fixtures 曾含私有图纸，已全部移除（红线：本地数据不外传）。
