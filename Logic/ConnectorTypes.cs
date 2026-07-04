using System;
using System.Collections.Generic;
using System.Linq;

namespace SystemDiagram_AddConnectorModule.Logic
{
    /// <summary>
    /// 接插件类型定义及分类管理
    /// </summary>
    public static class ConnectorTypes
    {
        /// <summary>
        /// 接插件分类及对应的块名称
        /// </summary>
        public static readonly Dictionary<string, List<string>> Categories =
            new Dictionary<string, List<string>>
            {
                { "网络接口", new List<string>
                    {
                        "RU_8P8C_Plug"
                    }
                },
                { "光纤接口", new List<string>
                    {
                        "RU_LC_Plug",
                        "RU_2LC_Plug",
                        "RU_SC_Plug",
                        "RU_2SC_Plug",
                        "RU_FC_Plug",
                        "RU_2FC_Plug",
                        "RU_ST_Plug",
                        "RU_2ST_Plug"
                    }
                },
                { "视频接口", new List<string>
                    {
                        "RU_HDMI_Plug",
                        "RU_DP_Plug",
                        "RU_VGA_Plug",
                        "RU_DVI_Plug",
                        "RU_MiniDP_Plug"
                    }
                },
                { "音频类接口", new List<string>
                    {
                        "RU_X3m_Plug",
                        "RU_X4m_Plug",
                        "RU_X5m_Plug",
                        "RU_X6m_Plug",
                        "RU_X3f_Plug",
                        "RU_X4f_Plug",
                        "RU_X5f_Plug",
                        "RU_X6f_Plug"
                    }
                },
                { "音箱类接口", new List<string>
                    {
                        "RU_PHX_Plug",
                        "RU_NL4m_Plug",
                        "RU_NL8m_Plug"
                    }
                },
                { "同轴接口", new List<string>
                    {
                        "RU_BNC_Plug",
                        "RU_BNC75_Plug",
                        "RU_BNC50_Plug",
                        "RU_SMA_Plug",
                        "RU_TNC_Plug"
                    }
                },
                { "射频接口", new List<string>
                    {
                        "RU_N-TYPE_Plug",
                        "RU_F-TYPE_Plug"
                    }
                },
                { "串口接口", new List<string>
                    {
                        "RU_DB9m_Plug",
                        "RU_DB9f_Plug",
                        "RU_DB25m_Plug",
                        "RU_DB25f_Plug"
                    }
                }
            };

        /// <summary>
        /// 获取所有接插件块名称的平铺列表
        /// </summary>
        public static List<string> GetAllBlockNames()
        {
            return Categories.SelectMany(kv => kv.Value).ToList();
        }

        /// <summary>
        /// 接插件属性块的宽度（沿多线段方向的偏移量）
        /// 块基点[0,0,0]，左上角[-10, 1.5]，右下角[0, -1.5]
        /// </summary>
        public const double BlockWidth = 10.0;

        /// <summary>
        /// 接插件属性块的高度（垂直于多线段方向）
        /// </summary>
        public const double BlockHeight = 3.0;
    }
}
