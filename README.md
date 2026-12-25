# 蒋淞臣｜项目作品集

上海建桥学院 · 电子科学与技术本科在读 · AI 应用、模型评测与技术测试

[技术项目](#技术项目) · [电子设计](#电子设计) · [视频作品](#视频作品) · [品牌宣讲](#品牌宣讲)

## 技术项目

### 小蒋 1.0 · 本地多模态对话

参与 Windows 客户端集成，使用 C#、Windows Forms 和 Ollama 接入 Qwen3.5 9B。客户端支持中文对话、截图输入和流式回复。用一张模拟报错图做验收，模型读出错误码 **0x80070002**，并识别出 Windows 更新场景。

[客户端源码](xiaojiang/Xiaojiang.cs) · [模型配置](xiaojiang/Modelfile.xiaojiang) · [模拟报错图](media/test.png) · [客户端实测回复](media/chat.jpg)

### 黑洞星辰 · 手势驱动 3D 交互

[在线体验](https://jsc-6-9.github.io/gravity-field-01/) · [项目代码](https://github.com/JSC-6-9/gravity-field-01)

提供手部识别样本，借助 Codex 参与 Three.js 与 MediaPipe 集成，调整双手控制与星体运动。92 项 Node.js 自动化测试全部通过，覆盖掌心朝向、命中判断和动作状态等逻辑。已在 Chrome 验证鼠标展开与聚拢，并完成真人手势与交互延迟测试。 [测试明细](tests/gravity.txt)

![黑洞星辰运行截图](media/gravity.jpg)

### 余味 AfterScent · 三维粒子与手势交互

在开源项目基础上，借助 Codex 调整手势识别与三维模型效果。通过 GPU 插值控制约 3.6 万个粒子，张手分解、握拳聚合，捏合可选取照片。已完成真人手势与交互延迟测试，并在 Chrome 验证照片查看、场景调节和复位。

[在线体验](https://jsc-6-9.github.io/afterscent-gesture-demo/) · [项目源码](https://github.com/JSC-6-9/afterscent-gesture-demo) · [演示视频](media/afterscent.mp4)

### GPT-SoVITS · 本地语音部署与测试

配置 Python 和 Miniforge 环境，运行本地语音生成工具，将生成样例与参考音频做听感对比。样例音色相近，音调、语速和语气仍有差异。结论限于已有样例的主观听感。



## 电子设计

使用嘉立创 EDA 完成四款电路板的原理图与 PCB 设计，四款均已打板并完成功能测试。

- **STM32G474RET6 开发板** · [原理图](media/stm32-sch.jpg) · [PCB](media/stm32-pcb.jpg)
- **UART 扩展板（四层）** · [原理图](media/uart-sch.jpg) · [PCB](media/uart-pcb.jpg)
- **Zigbee 学习板** · [原理图](media/zigbee-sch.jpg) · [PCB](media/zigbee-pcb.jpg)
- **USB 简易电流表** · [原理图](media/usb-sch.jpg) · [PCB](media/usb-pcb.jpg)

## 视频作品

- [《夏日列车与星海》](media/summer-train.mp4) · 27.5 秒
- [《NightDuel · 真人与火柴人对战》](media/nightduel.mp4)将真人动作、火柴人动画和打击特效合成。
- [《当我用 AI 剪辑 AI 制作的视频》](media/edit.mp4)展示 AI 辅助剪辑过程和成片。

## 品牌宣讲

2026 年 5 至 6 月，在昱缘堂参与食材与有机产品项目分析，制作昱缘堂与北极公社品牌宣讲 PPT，剪辑产品视频。

**昱缘堂** · [第 1 页](media/full1.jpg) · [第 3 页](media/full3.jpg) · [第 6 页](media/full6.jpg) · [第 15 页](media/full15.jpg)

**北极公社** · [第 4 页](media/arctic4.jpg) · [第 7 页](media/arctic7.jpg) · [第 17 页](media/arctic17.jpg) · [第 19 页](media/arctic19.jpg) · [第 32 页](media/arctic32.jpg) · [第 33 页](media/arctic33.jpg)
