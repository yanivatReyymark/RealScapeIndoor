# Unity 6000.3.16f1

Windows x64 build and startup verified on RTX 4070 Laptop GPU. The 6000.3.16f1 player loaded 585600 terrain triangles, five structures and 3536 plants.

Before the engine migration, the same 1920×1080 offscreen benchmark used three passes of eight views per mode with vegetation and dynamic LOD enabled. Mean frame time changed from 0.7228 to 0.7088 ms, p95 from 0.9477 to 0.8906 ms. Variation between runs exceeds the mean difference. These are render loop timings, not displayed frame rates. The active infrastructure collider count increased from 25 to 49. The gate raycast passed.

The first 68 minutes of the task included waits and an interruption. GPU samples separated by more than three seconds were excluded from integration. Coverage was 46.4 minutes with 17.25 Wh for the entire GPU. Token counters stop before the final backup and exclude later retries.
