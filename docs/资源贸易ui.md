# BI 资源贸易界面：源码摘录与解析
# 本文件为阅读用解析脚本，不是可直接加载的 HOI4 脚本。
# 下列片段保留源码关键语句，但省略外围作用域与无关分支；请勿直接覆盖源文件。
# 源码路径均相对于模组根目录 D:\SteamLibrary\steamapps\workshop\content\394360\1851181613。

# 一、页面基准：原版 countrytradeview 被整体改写
# 来源：interface/countrytradeview.gui:3-10

	containerWindowType = {
		name = "countrytradeview"
		position = { x=-606 y= 111 }	
		show_position = { x=-11 y = 111 }
		show_animation_type = decelerated
		hide_animation_type = accelerated
		animation_time = 300	
		size = { width=1078 height=100%% }

# 解析：原版同名文件 1102 行，BICE 这份 1131 行，是覆盖式改写而非新增追加。
# 原版为 position y=78、size width=689；BICE 改成宽 1078、下移到 y=111，
# 把整页加宽下移，腾出顶部一条交给 scripted GUI 覆盖层。
# 因为文件名与容器名 "countrytradeview" 都与原版一致，引擎照常把它当原版贸易页加载，
# 只是尺寸与子容器布局被整体替换。这是"同名覆盖"路线，不需要任何 replace_path。
# height=100%% 的双百分号写法在本文件多处出现，是源码原样，不是笔误。

# 二、scripted GUI 覆盖层：BI_trade_view_menu
# 来源：common/scripted_guis/BI_tab_view.txt:384-388

	BI_trade_view_menu = {
		context_type = player_context
		
		window_name = "trade_view_menu_container"
		parent_window_token = trade_tab

# 来源：interface/_BI_misc_scripted_gui.gui:1047-1049

	containerWindowType = {
		name = "trade_view_menu_container"
		position = { x = 550 y = 200 }

# 解析：BI_trade_view_menu 是脚本层窗口（BI_tab_view.txt:384-512），它不新建页面，
# 而是把 interface/_BI_misc_scripted_gui.gui:1047 的 containerWindowType
# trade_view_menu_container 挂到顶部 tab 令牌 trade_tab 上。
# parent_window_token 用于"挂在原版某页上"；同文件其它窗口用 parent_window_name
# （如 BI_army_view_menu 的 army_tab_hook），两种写法不通用，移植时不要混。
# (550,200) 是 trade_tab 页内坐标，不是屏幕坐标。子元素大量使用负坐标
# （如 resources_factor 的 x=-585、global_resource_entry 的 x=-544），
# 靠这些偏移把覆盖层拉到贸易页左侧与上缘之外。移植时若改父页尺寸，
# 必须先重算这些负偏移，否则整条资源带会跑出可视区。

# 三、动态列表：两个 gridbox 的数组绑定
# 来源：common/scripted_guis/BI_tab_view.txt:390-401

		dynamic_lists = {
			resource_list = {   
				array = global.resources
		  		change_scope = yes
				entry_container = "global_resource_entry"
			}
			trade_bonus_list = {   
				array = trade_bonus
		  		change_scope = yes
				entry_container = "trade_bonus_entry"
			}
		}   

# 解析：两个动态列表。resource_list 绑全局数组 global.resources，逐项渲染成
# global_resource_entry；trade_bonus_list 绑国家数组 trade_bonus，渲染成 trade_bonus_entry。
# change_scope = yes 表示每个条目在执行 trigger/effect 时把作用域切到数组元素（v），
# 所以 gui 里才能写 [?global.resource_export@var:v] 这种以 v 为下标的取值。
# 注意 global.resources 的元素是资源令牌而不是数量，数组长度决定渲染多少个格子。

# 四、子页面切换：只有一个 flag，不是三个
# 来源：common/scripted_guis/BI_tab_view.txt:403-418

		properties = {
			open_overview = { frame = open_overview }
			open_energy = { frame = open_energy }
			flag = { image = [This.GetFlag] }
			trade_bonus_toggle_subject = { frame = subject_frame }
		}

		effects = {
			open_overview_click = {
				clr_country_flag = ui_show_energy
				
				set_variable = { ui_refinery_overlay = global.num_days }
			}
			open_energy_click = {
				set_country_flag = ui_show_energy
			}

# 来源：common/scripted_guis/BI_tab_view.txt:486-501

			open_overview_click_enabled = {
				if = {
					limit = {
						has_country_flag = ui_show_energy
					}
					set_temp_variable = { open_overview = 2 }
				}
			}
			open_energy_click_enabled = {
				if = {
					limit = {
						NOT = { has_country_flag = ui_show_energy }
					}
					set_temp_variable = { open_energy = 2 }
				}
			}

# 解析：穷举全模组 ui_show_* / ui_hide_* 后确认，与本页相关的只有 ui_show_energy
# 与 ui_hide_subject_trade 两个 flag，没有第三个。所谓"资源 / 能源 / 精炼厂"三视图
# 实际是两态：默认显示精炼厂页，置位后显示能源页；资源带在两态下都在，不是可切换视图。
# *_click_enabled 不是布尔判定，而是"若需要切换就把 frame 设成 2"：
# frame 1 表示已选中、frame 2 表示可点，靠 properties 的 frame 绑定回按钮贴图。
# 因此点当前页的按钮不会有反应（不满足切换条件，frame 保持 1），这是刻意的。
# ui_refinery_overlay 记的是 global.num_days，仅用于刷新计时，不参与任何可见性判定。

# 五、两个入口按钮的贴图与位置
# 来源：interface/_BI_misc_scripted_gui.gui:1051-1078

		iconType = {
			name = "glowidea"
			position = { x = 52 y = 11 }
			quadTextureSprite = "GFX_spirit_glow"
			scale = 1
		}
		buttonType = {
			name = "open_overview"
			position = { x = 6 y = 48 }
			quadTextureSprite = "GFX_tab_large_trade"
			buttonFont = "hoi_18mbs"
			buttonText = "Refineries"
			frame = 1
		}
		iconType = {
			name = "glow"
			position = { x = 6 y = 45 }
			quadTextureSprite = "GFX_new_equipment_glow_large"
			scale = 0.55
		}
		buttonType = {
			name = "open_energy"
			position = { x = 259 y = 48 }
			quadTextureSprite = "GFX_tab_large_trade"
			buttonFont = "hoi_18mbs"
			buttonText = "Energy"
			frame = 2
		}

# 来源：common/scripted_guis/BI_tab_view.txt:503-510

			glow_visible = {
				has_country_flag = ui_show_energy
				check_variable = { ui_refinery_alert > 0 }
			}
			glowidea_visible = {
				has_country_flag = ui_show_energy
				check_variable = { ui_refinery_alert > 0 }
			}

# 解析：两个按钮共用同一张 GFX_tab_large_trade，靠 frame 1/2 取不同帧，水平间距 253 px。
# buttonText 直接写英文字面量，没有走 loc key，因此这两个按钮在任何语言下都不本地化，
# 是源码遗留问题，移植到 super kr 时应改成 loc key。
# 两个 glow（glowidea 在 (52,11)、glow 在 (6,45)）的可见条件相同：处于能源页
# 且 ui_refinery_alert > 0，即"能源页里还有未处理的精炼厂告警"。
# ui_refinery_alert 由 _resources_scripted_effects.txt:3006/3039-3040/3435/3459-3460 维护，
# 累加的是 ui_refinery_potential@steel / @aluminium，后者取自 unused_refinery_output@<res>。

# 六、资源带：十列手工写死，不由脚本生成
# 来源：interface/_BI_misc_scripted_gui.gui:1292-1303（第 1 列 oil）

		containerWindowType = { 
			name = "oil"
			position = { x = -450 y = -153 }
			
			buttonType ={
				name ="resources_icon"
				spriteType = "GFX_resources_strip"
				position = { x= 14 y = 5 }
				frame = 1
				alwaystransparent = yes
			}		
		}

# 来源：interface/_BI_misc_scripted_gui.gui:1304-1337（第 2 列 aluminium）

		containerWindowType = { 
			name = "aluminium"
			position = { x = -381 y = -153 }
			
			buttonType ={
				name ="resources_icon"
				spriteType = "GFX_resources_strip"
				position = { x= 14 y = 5 }
				frame = 2
				alwaystransparent = yes
			}		
			
			instantTextBoxType = { 
				name = "produced"
				position = { x = 20 y = 36 }
				font = "hoi_16mbs"
				text = "[?resource_produced@aluminium|0+]"
				maxWidth = 50
				maxHeight = 18
				format = right
				alwaystransparent = yes
			}
			instantTextBoxType = {
				name = "aluminium"
				position = { x = 28 y = 8 }
				font = "hoi_20bs"
				text = "[?resource@aluminium|0+]"
				maxWidth = 45
				maxHeight = 26
				format = right
				pdx_tooltip = ALUMINIUM_OVERVIEW_TOOLTIP
				pdx_tooltip_delayed = aluminium_desc
			}
		}

# 解析：资源带是十段几乎相同的手写 containerWindowType，不是 dynamic_list，
# 也不是 gridbox。十列全部 y=-153，x 从 -450 起每列 +69（food 例外 +70）：
#   oil -450 / aluminium -381 / rubber -312 / tungsten -243 / steel -174 /
#   chromium -105 / bauxite -36 / coal 33 / iron 102 / food 172
# 每列结构固定为：resources_icon 按钮（GFX_resources_strip + frame）+ 可选 produced
# 文本框 + 以资源名为 name 的结余文本框。
# oil 列只有图标没有数字；aluminium/rubber/tungsten/steel/chromium 用
# [?resource@<name>|0+] 与 [?resource_produced@<name>|0+] 的引擎直读；
# 从 bauxite 起（1474-1723）改用 [GetBauxiteCurrent] 一类 scripted loc，
# 因为引擎不认识这些新增资源。
# 要加第 11 种资源，必须同时改：新列坐标、max_slots_horizontal、
# global.resources 数组三处，少一处就错位或多出空格。

# 七、frame 1..10 的语义与 sprite 帧数
# 来源：interface/general_stuff.gfx:275-285

	spriteType = {
		name = "GFX_resources_strip"
		texturefile = "gfx/interface/resources_strip.dds"
		noOfFrames = 24
	}

	spriteType = {
		name = "GFX_missing_resources_strip"
		texturefile = "gfx/interface/missing_resources_strip.dds"
		noOfFrames = 24
	}

# 解析：frame 下标与资源的对应关系由 gui 写死，实测为
#   0 = 空/占位（未被任何列引用）
#   1 oil、2 aluminium、3 rubber、4 tungsten、5 steel、6 chromium、
#   7 bauxite、8 coal、9 iron、10 food
# 该映射在另一处独立复用，可交叉验证：history/units/_BI_array_generation.txt:2565-2581
# 按 global.storage 顺序 {rubber,steel,aluminium,tungsten,chromium,bauxite,coal,iron}
# 写入 global.storage_frame = {3,5,2,4,6,7,8,9}，与上表逐项完全一致。
# 另一处旁证：localisation/english/BI_scripted_gui_l_english.yml:1589 的
# MIN_ORE_EXPORT_TOOLTIP 用 £resources_strip|7 £resources_strip|8 £resources_strip|9
# 表示"矿石=铝土/煤/铁"，正好对上 7/8/9。
# dds 共 24 帧、10 帧有用，其余留空；移植时若沿用原版 resources_strip.dds
# （同为 24 帧但帧序不同），必须整张替换，不能只改 frame 数字。

# 八、六行数值表：由引擎填充，BICE 只挪位置
# 来源：interface/countrytradeview.gui:211-232

		containerWindowType = {
			name = "resources"
			position = { x = 10 y = 44 }	
			size = { width = 1794 height = 156 }
			verticalScrollbar = "right_vertical_slider"

			iconType = {
				name ="resources_bg"
				spriteType = "GFX_trade_resource_bg"
				position = {x=0 y=0}
			}

			instantTextboxType = {
				name = "produced_title"
				position = { x=12 y=38 }
				font = "hoi_16mbs"
				text = "TRADEVIEW_RES_PRODUCED"
				maxWidth = 78
				maxHeight = 18
				format = left
			}

# 来源：interface/countrytradeview.gui:234-287（其余五行标题，仅列关键行）

			instantTextboxType = {
				name = "imported_title"
				position = { x=12 y=57 }
				text = "TRADEVIEW_RES_IMPORTED"
			}
			instantTextboxType = {
				name = "exported_title"
				position = { x=12 y=76 }
				text = "TRADEVIEW_RES_EXPORTED"
			}
			instantTextboxType = {
				name = "special_project_title"
				position = { x=12 y=96 }
				text = "TRADEVIEW_RES_SPECIAL_PROJECT"
			}
			instantTextboxType = {
				name = "production_line_title"
				position = { x=12 y=116 }
				text = "TRADEVIEW_RES_PRODUCTION_LINES"
			}
			instantTextboxType = {
				name = "needed_title"
				position = { x=12 y=141 }
				text = "TRADEVIEW_RES_SURPLUS"
			}

# 来源：interface/countrytradeview.gui:289-295

			gridBoxType = {
				name = "resources_grid" 
				position = { x = -86 y = 1 }
				size = { width = 422 height = 100%% }
				slotsize = { width = 69 height = 156 }
				max_slots = { x = 10 y = 1 }
			}

# 来源：localisation/english/trade_l_english.yml:15-20

 TRADEVIEW_RES_PRODUCED:2 "Extracted:"
 TRADEVIEW_RES_SURPLUS:0 "Surplus:"
 TRADEVIEW_RES_IMPORTED:0 "Imported:"
 TRADEVIEW_RES_EXPORTED:0 "Exported:"
 TRADEVIEW_RES_SPECIAL_PROJECT: "Projects:"
 TRADEVIEW_RES_PRODUCTION_LINES: "Production:"

# 解析：六行标题按 y=38/57/76/96/116/141 排列，对应上面六个 loc key，英文文案即
# Extracted / Imported / Exported / Projects / Production / Surplus。
# 六个都是原版 key，BICE 没有改名，只是把标题从原版的独立容器 trade_icon_and_bg
# 搬进了 resources 容器本身；原版该容器位于 y=155、size 655x210、slotsize 79、max_slots 7，
# BICE 改成 y=44、size 1794x156、slotsize 69、max_slots 10。
# 表格是"每列一种资源"，不是"每行一种资源"：69 px 宽的一列里纵向叠六个数，
# 左侧那一列标题是固定的行名。列数由 max_slots x=10 与 global.resources 的 10 项共同决定。
# 表宽 1794 远超父页 1078，是刻意让表格横向溢出；gridBox 的 x=-86 又比原版 101
# 左移 187 px，于是前两格落在标题文字左侧。是否被父容器裁掉取决于 clipping 设置，
# 本地未能确认实际取舍，移植时需在游戏里实测。

# 九、每格数值的来源：三个按钮与七格文本
# 来源：interface/countrytradeview.gui:731-753

	containerWindowType = {
		name = "resources_info_entry"
		position = { x = 0 y = 1 }	
		size = { width = 150 height = 100 }
		clipping = no
		
		buttonType ={
			name ="resources_icon"
			#spriteType = "GFX_resources_strip"
			position = { x= 10 y= 2 }
			spriteType = "GFX_transparent_button"
			size = { x = 68 y = 160 }	
			clicksound = none
		}		
		
		instantTextboxType = {
			name = "balance"
			position = { x=27 y=8 }
			font = "hoi_20bs"
			maxWidth = 45
			maxHeight = 18
			format = right
		}

		instantTextboxType = {
			name = "produced"
			position = { x=20 y=37 }
			font = "hoi_16mbs"
			maxWidth = 50
			maxHeight = 18
			format = right
		}

# 来源：interface/countrytradeview.gui:764-816（其余五格，仅列 name 与 y）

		instantTextboxType = {
			name = "imported"
			position = { x=20 y=57 }
		}
		instantTextboxType = {
			name = "exported"
			position = { x=20 y=76 }
		}
		instantTextboxType = {
			name = "special_project"
			position = { x=20 y=95 }
		}
		instantTextboxType = {
			name = "production_line"
			position = { x=20 y=114 }
		}
		instantTextboxType = {
			name = "needed"
			position = { x=20 y=133 }
		}
		instantTextboxType = {
			name = "neededType"
			position = { x=14 y=133 }
			maxWidth = 60
		}

# 来源：interface/countrytradeview.gui:818-824

		buttonType = {
			name = "cancel_imports"
			position = { x= 46 y= 164 }
			pdx_tooltip = "CANCEL_RESOURCE_IMPORT"
			quadTextureSprite ="GFX_cancel_import_button"
			clicksound = click_default
		}

# 解析：这是 resources_grid 里每个 slot 的模板。含 balance 在内共七个数值文本框
# （balance 顶栏大号结余，下面六格恰好对应六个行标题的 y），加两个按钮：
# resources_icon 是覆盖整格的透明点击区（68x160，clicksound = none），
# cancel_imports 是取消进口的小按钮。
# 关键点：七个文本框全都没有 text = 赋值，也没有绑任何 property。
# 也就是说六格数字由引擎直接写进每个 slot，脚本侧一个字都不参与。
# 由此回答"数字从哪来"：Extracted / Imported / Exported / Projects / Production / Surplus
# 走的是引擎的资源记账，不是 global.resource_extracted@var:x 之类的 mod 变量。
# 全模组搜不到任何写入 resource_produced@ 的语句、只有读取（见第十一节），
# 反向印证它是引擎侧提供的值。resources_icon 的点击由引擎处理（打开贸易），BICE 没有拦截。

# 十、动态列表的条目模板：global_resource_entry 与 trade_bonus_entry
# 来源：interface/_BI_misc_scripted_gui.gui:1725-1739

		containerWindowType = {
			name = "global_resource_entry"
			position = {x = -544 y = 47 }
			
			# this grid will be dynamically populated
			gridboxtype = {
				name = "resource_list"
				position = { x = 0 y = 0}   
				size = { width = 50 height = 81 }
				slotsize = { width = 53 height = 81 } #if width or height is 1, it will use slot element's dimension
				
				max_slots_horizontal = 11
				max_slots_vertical = 1
			}
		} 

# 来源：interface/_BI_misc_scripted_gui.gui:1834-1861

	containerWindowType = {
		name = "global_resource_entry"
		position = {x = 0 y = 0 }
		size = { width = 262 height = 81 }
		
		instantTextboxType = { 
			name = "export"
			position = { x=11 y=40 }
			font = "hoi_16mbs"
			text_color_code = Y
			text = "[?global.resource_export@var:v|0]"
			maxWidth = 50
			maxHeight = 31
			format = centre
			pdx_tooltip = GLOBAL_RESOURCE_EXPORT
		}
		instantTextboxType = {
			name = "import"
			position = { x=11 y=53 }
			font = "hoi_16mbs"
			text_color_code = C
			text = "[?global.resource_import@var:v|0]" 
			maxWidth = 50
			maxHeight = 31
			format = centre
			pdx_tooltip = GLOBAL_RESOURCE_IMPORT
		}
	}

# 解析：注意这里有两个同名容器 global_resource_entry，不是一个笔误：
# 1725 那个是**宿主**，位置 (-544,47)，内部只放一个 gridbox resource_list，
# 槽位 53x81、横向 11 格；1834 那个是**条目模板**，262x81，只画 export / import 两行数。
# 动态列表按 entry_container 名字找模板，两条同名定义分处不同层级，由引擎按作用域解析。
# 11 格槽位与 global.resources 的 10 项：多出的 1 格留空。
# 数值来自 global.resource_export / global.resource_import 两个全局数组，
# 用 @var:v 以当前条目元素为下标；|0 表示取整、不显示正号。
# trade_bonus_list 的形状相同（gui:1754-1775 宿主、1777-1832 模板），
# 模板里画目标国旗 flag、autonomy/idea/favour 三个互斥图标与
# [?trade_bonus_value^i|%0-=]，格式码 %0-= 表示百分比、正数带减号、零留空。

# 十一、BICE 自己算的那套账：resource_produced@ 与 export_offset@
# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:504-517

defined_text = { # Country
	name = GetIronProduced
	text = { 
		trigger = { 
			set_temp_variable = {
				t = {
					value = resource_produced@iron
					add = export_offset@iron
				}
			}
		}
		localization_key = t07996
	}
}

# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:518-576

defined_text = { # Country
	name = GetIronCurrent
	text = { 
		trigger = {
			#set_temp_variable = { t = resource_produced@iron }
			#add_to_temp_variable = { t = export_offset@iron }
			#subtract_from_temp_variable = { t = resource_exported@iron }
			#add_to_temp_variable = { t = resource_imported@iron }
			
			set_temp_variable = {
				t = {
					value = resource_produced@iron
					add = export_offset@iron
					subtract = resource_exported@iron
					add = resource_imported@iron
				}
			}
			
			set_temp_variable = { iron_deficit = conversion_actual_use_@iron }
			
			set_temp_variable = {
				used_and_avb = {
					value = resource_produced@iron
					add = export_offset@iron
					subtract = resource_exported@iron
					add = resource_imported@iron
					#subtract = conversion_use_@iron
					#add = conversion_use_@iron
				}
			}
			
			subtract_from_temp_variable = { iron_deficit = used_and_avb }
			
			set_temp_variable = { avb_iron = t }
			
			if = {
				limit = {
					check_variable = { iron_deficit > 0 }
				}
				
				subtract_from_temp_variable = { t = conversion_actual_use_@iron }
			}
			else = {
				subtract_from_temp_variable = { t = conversion_use_@iron }
			}
			#clamp_temp_variable = { var = t min = 0 }
			
		}
		localization_key = t07996
	}
}

# 解析：@ 后跟 token 名，表示"以资源令牌为下标的数组"。参与的成员有
#   resource_produced / resource_exported / resource_imported   （引擎侧）
#   export_offset / conversion_use_ / conversion_actual_use_      （mod 侧变量）
# GetIronCurrent 的完整公式：
#   avail   = produced + export_offset - exported + imported
#   deficit = conversion_actual_use - avail
#   avail > 0 时 t = avail - conversion_actual_use
#   否则       t = avail - conversion_use
# 并把中间量写进 avb_iron / iron_deficit，供别处复用；同一套结构在
# GetBauxiteCurrent:608、GetCoalCurrent:683、GetFoodCurrent:823 各重复一遍。
# export_offset@ 是 mod 自己维护的：_resources_scripted_effects.txt:5154-5157
# 先把 export_offset@coal/@iron/@bauxite/@food 清零，:5187/:5217-5218/:5254 再按
# 实际产量写回，然后经 common/dynamic_modifiers/1_BI_modifiers.txt:87-92 映射成
# country_resource_cost_coal / _iron / _bauxite / _food 四个修正，从而影响引擎的
# 出口比例。也就是说：引擎的"产量"被 mod 用一个出口偏移量二次修正了。
# 只有 bauxite / coal / iron / food 四个新增资源有这套完整账本；
# oil / aluminium / rubber / tungsten / steel / chromium 六个原版资源在资源带里
# 仍然走 [?resource@<name>|0+] 直读，两条路径并存是本 UI 最容易看错的地方。

# 十二、scripted loc 的函数名与它们写出的临时变量
# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:578-591

defined_text = { # Country
	name = GetIronNeed
	text = { 
		trigger = {
			set_temp_variable = { t = conversion_use_@iron }
			set_temp_variable = { iron_need = t }
			multiply_temp_variable = { t = -1 }
			
			set_temp_variable = { iron_need_max = conversion_actual_use_@iron }
			set_temp_variable = { iron_need_max_t = iron_need_max }
			multiply_temp_variable = { iron_need_max = -1 }
		}
		localization_key = t0R4342
	}
}

# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:593-605

defined_text = { # Country
	name = GetBauxiteProduced
	text = { 
		trigger = {
			set_temp_variable = {
				t = {
					value = resource_produced@bauxite
					add = export_offset@bauxite
				}
			}
		}
		localization_key = t07996
	}
}

# 解析：三类函数各写不同的临时变量，gui 读的正是这些变量名，改名就断链：
#   Get<X>Produced  -> 写 t，loc t07996（绿色带符号数字）
#   Get<X>Current   -> 写 t（另带 avb_<x>、<x>_deficit），loc t07996
#   Get<X>Need      -> 写 t、<x>_need、<x>_need_max，loc t0R4342（红色）
# 已确认的定义行：
#   GetIronProduced:505、GetIronCurrent:519、GetIronNeed:579、
#   GetBauxiteProduced:594、GetBauxiteCurrent:608、GetBauxiteNeed:634、
#   GetCoalProduced:668、GetCoalCurrent:683、GetCoalNeed:774、
#   GetFoodProduced:809、GetFoodCurrent:823、GetFoodNeed:847、GetFoodConsumedPop:890、
#   GetChromiumCurrent:940、GetEnergyDeficit:1089、GetEnergyProduction:1129、
#   GetEnergySurplus:1148、GetTextForRatio:1328、GetColorEnergy:1364。
# gui 侧对应绑定见 interface/_BI_misc_scripted_gui.gui:1490/1500/1522/1532（bauxite），
# 以及 coal 1555/1565/1587/1597、iron 1620/1630/1641/1662、food 1685/1695/1706。
# 关键点：scripted loc 的 trigger 块在执行时写入变量，是"函数顺便赋值"的用法，
# 因此同一个 GetXCurrent 被 gui 和脚本两处调用时会互相覆盖临时变量 t。
# 这也意味着这些函数有副作用，不能当纯函数反复调用。

# 十三、刷新时机：dirty 计数器与 on_daily 增量
# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:3-13

	BI_resource_conversion_window = {   
		context_type = player_context 
		  
		window_name = "BI_resource_conversion_container"
		parent_window_token = trade_tab 
  
		visible = {
			NOT = { has_country_flag = ui_show_energy }
		}
		
		dirty = ui_refinery

# 来源：common/on_actions/_BI_on_actions.txt:4-11、35-46

    on_daily = {
		effect = {
			if = { #This is the biggest performance drain - after this it only runs on the player countries, which are very few
				limit = { #only for players or playtesters
					has_country_flag = player
				}
				# ……
				update_resource_conversion_daily = yes
				update_energy_daily = yes
				update_food_consumption = yes
				# ……
				update_resource_storage = yes

# 来源：common/on_actions/_BI_on_actions.txt:53-65

				add_to_variable = { ui_topbar_update = 1 }
				add_to_variable = { BI_topbar_update = 1 }
				add_to_variable = { ui_selected_law = 1 }	
				# ……
				add_to_variable = { ui_energy_pie1 = 1 }
				add_to_variable = { ui_energy_pie2 = 1 }

# 来源：common/on_actions/_BI_on_actions.txt:81-102

				if = {
					limit = {
						check_expr = {
							value = modifier@min_export
							add = modifier@min_ore_export
							add = modifier@min_coal_export
							add = modifier@min_food_export
							
							not_equals = last_min_export
						}
					}
					set_variable = { 
						last_min_export = {
							value = modifier@min_export
							add = modifier@min_ore_export
							add = modifier@min_coal_export
							add = modifier@min_food_export
						}
					}
					update_resource_assembly = yes
					update_resource_production = yes
				}

# 解析：dirty 字段填的是一个变量名，变量值一变整窗重绘。BICE 统一用
# add_to_variable = { <flag> = 1 } 自增来触发，不写 dirty = { ... } 表达式。
# 精炼厂页的 ui_refinery 由 _resources_scripted_effects.txt:2599 与
# BI_resources_scripted_gui.txt:115/136/149/318/381/394（点击后自增）共同推进。
# 两个饼图分别吃 ui_energy_pie1 / ui_energy_pie2，on_daily 无条件各 +1。
# on_daily 的整段重活被 _BI_on_actions.txt:8-11 的 has_country_flag = player 夹住，
# 只有玩家（含 playtester）跑；AI 分支在 on_weekly，见同文件 :557。
# 最后那段 min_export 变化检测很重要：四个出口比例修正的加总一旦与上次记录不同，
# 就重算 update_resource_assembly / update_resource_production，
# 否则改了贸易法案后资源带的 Extract 值不会立刻变。
# 移植时若漏掉 on_daily 里的 ui_energy_pie1/2 自增，饼图会停在首次渲染的帧。

# 十四、能源页：入口、容器与三个数字
# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:1789-1797

	BI_energy_window = {   
		context_type = player_context
		  
		window_name = "BI_energy_container"
		parent_window_token = trade_tab 
		
		visible = {
			has_country_flag = ui_show_energy
		}

# 来源：interface/_BI_misc_scripted_gui.gui:7899-7911

	containerWindowType = {  
		name = "BI_energy_container" 
		position = { x = 555 y = 287 }   
		size = { width = 530 height = 100%% }
		margin = { bottom = 10 }
		verticalScrollbar = "right_vertical_slider"
		smooth_scrolling = yes
		scroll_wheel_factor = 40
	
		background = {
			name = "Background"	
			spriteType ="GFX_tiled_window_transparent"
		} 

# 来源：interface/_BI_misc_scripted_gui.gui:7951-7979

			instantTextBoxType = {      
				name = "energy_cost"
				position = { x = 15 y = 85 }
				font = "hoi_18mbs" 
				text = "Deficit: [GetEnergyDeficit]"	
				text_color_code = R
				maxWidth = 150
				maxHeight = 20
				format = left 
				pdx_tooltip = ENERGY_CONSUMPTION_TOOLTIP
			}
			
			instantTextBoxType = {      
				name = "energy_produced"
				position = { x = 153 y = 85 }
				font = "hoi_18mbs" 
				text = "Production: [GetEnergyProduction]"	
				text_color_code = Y
				maxWidth = 200
				maxHeight = 20
				format = centre 
				pdx_tooltip = ENERGY_PRODUCTION_TOOLIP
			}
			
			instantTextBoxType = {      
				name = "energy_gain"
				position = { x = 345 y = 85 }
				font = "hoi_18mbs" 
				text = "Surplus: [GetEnergySurplus]"	

# 解析：能源页与精炼厂页是同一父窗口（trade_tab）下的两个平级窗口，
# 位置尺寸完全相同（555,287，530 宽，100%% 高），靠 ui_show_energy 互斥显示，
# 所以"切换页面"实际是"切 visible"，两个容器一直存在于树里。
# 精炼厂容器 BI_resource_conversion_container 见 gui:6322-6334，坐标同为 (555,287)，
# 也带 verticalScrollbar = "right_vertical_slider" 与 scroll_wheel_factor = 40，
# 两个页面都是整页滚动容器。
# 三个数字分别绑 GetEnergyDeficit / GetEnergyProduction / GetEnergySurplus。
# 坑一：gui 里第一个文本框名叫 energy_cost，显示的却是 "Deficit:"，命名与语义相反。
# 坑二：ENERGY_PRODUCTION_TOOLIP 少一个 L，loc 文件里同样拼错，不要"修正"，
#       否则 gui 与 loc 的键不再对应。
# 能源页还有 production / deficit 两个进度条与三组 civilian/military/naval/conversion
# 小图标，properties 见 BI_resources_scripted_gui.txt:1799-1853，
# 靠 frame = production_bar_frame 一类临时变量驱动。

# 十五、能源饼图：100 片手工切片
# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:2440-2446

	energy_production_chart = {
		context_type = player_context
		    
		window_name = "energy_production_pie_chart"
		parent_scripted_gui = BI_energy_window
		
		dirty = ui_energy_pie1

# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:2448-2452、2545-2549

		properties = {   
			pie0 = { frame = pie_chart^0 }
			pie1 = { frame = pie_chart^1 }
			pie2 = { frame = pie_chart^2 }
			# ……无省略：共 pie0..pie99 一百项
			pie98 = { frame = pie_chart^98 }
			pie99 = { frame = pie_chart^99 }
		}

# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:2551-2595

		triggers = {  
			pie0_click_enabled = {
				set_temp_variable = { prod = energy_produced }
				subtract_from_temp_variable = { prod = 200 }
				
				set_temp_variable = { coal_ratio = energy_produced@coal }
				divide_temp_variable = { coal_ratio = prod }
				multiply_temp_variable = { coal_ratio = 100 }
				
				set_temp_variable = { fuel_ratio = energy_produced@fuel }
				divide_temp_variable = { fuel_ratio = prod }
				multiply_temp_variable = { fuel_ratio = 100 }
				
				set_temp_variable = { hydro_ratio = energy_produced@hydro }
				divide_temp_variable = { hydro_ratio = prod }
				multiply_temp_variable = { hydro_ratio = 100 }
				
				clear_temp_array = temp_arr
				resize_temp_array = { temp_arr = 100 }
				clear_temp_array = pie_chart
				all_of = {
					array = temp_arr
					
					if = {
						limit = {
							check_variable = { i < coal_ratio }
						}
						add_to_temp_array = { pie_chart = 1 }
					}
					else_if = {
						limit = {
							set_temp_variable = { t = coal_ratio }
							add_to_temp_variable = { t = fuel_ratio }
							check_variable = { i < t }
						}
						add_to_temp_array = { pie_chart = 2 }
					}
					else = {
						add_to_temp_array = { pie_chart = 3 }
					}
				}
				
			}

# 解析：这里没有真正的饼图控件。properties 里写死 pie0..pie99 共 100 项，
# 每项 frame = pie_chart^N，把一个长度 100 的临时数组逐格映射成图标帧号：
# 第 i 片落在 coal_ratio 以内填 1（煤）、落在 coal+fuel 以内填 2（油）、否则填 3（其它）。
# 切片在 pie0_click_enabled 里算——名字叫 click_enabled，实际是"渲染前求值"的 trigger
# 用法，而不是点击回调。
# 三个 ratio 都用 prod = energy_produced - 200 做分母：这个 200 是硬编码基数，
# 含义未在源码注释中说明，且没有零除保护（见第十八节坑四）。
# energy_consumption_chart（:2599）结构完全相同，只把 dirty 换成 ui_energy_pie2，
# 并改用能源消耗侧的分子。
# 移植代价：两段各 100 行 properties、两段 100 片循环、两个 dirty 计数器，一个都不能少。

# 十六、显示公式与已知坑
# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:1128-1145

defined_text = { # Country
	name = GetEnergyProduction
	text = { 
		trigger = {
			set_temp_variable = { production = energy_produced }
			
			set_temp_variable = {
				production_factor = {
					value = energy_produced
					divide = max_energy_production
				}
			}
		}
		localization_key = production0productionfactor04188
	}
}

# 来源：localisation/english/BI_scripted_gui_l_english.yml:2828-2831

 deficit0deficitfactor04814:0 "[?deficit|0] ([?deficit_factor|%0])"
 production0productionfactor04188:0 "[?production|0] ([?production_factor|%0])"
 surplus0surplusfactor06691:0 "[?surplus|0] ([?surplus_factor|%0])"
 t0Y7400:0 "[?t|0Y]"

# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:1088-1126
# 同文件的 GetEnergyDeficit 是正确写法，可作为修复模板：

defined_text = { # Country
	name = GetEnergyDeficit
	text = { 
		trigger = {
			set_temp_variable = {
				deficit = {
					value = energy_produced
					subtract = energy_cost
					multiply = -1
					clamp = { min = 0 max = 999999 }
				}
			}
			
			set_temp_variable = { t = energy_produced }
			if = {
				limit = {
					check_variable = { energy_cost > 0 }
				}
				divide_temp_variable = { t = energy_cost }
			}
			
			set_temp_variable = {
				deficit_factor = {
					value = 1
					subtract = t
					clamp = { min = 0 max = 999999 }
				}
			}
		}
		localization_key = deficit0deficitfactor04814
	}
}

# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:1171-1179

			set_temp_variable = {
				surplus_factor = {
					value = 1
					subtract = {
						value = energy_produced
						divide = max_energy_production
					}
				}
			}

# 解析：这就是 "Production: 0 (4294967%)" 的来源，链条完整可查：
#   1) loc 模板是 "0 (百分比)"，括号里是 production_factor，格式码 |%0 会乘 100 取整；
#   2) production_factor = energy_produced / max_energy_production，此处没有零除保护；
#   3) max_energy_production 由 _resources_scripted_effects.txt:4522-4524 装配：
#        max_energy_production = energy_gain
#        add_to_variable = { max_energy_production = energy_hydro }
#        add_to_variable = { max_energy_production = constant:energy.gain.base }
#      国家没有电厂、energy_hydro 为 0 时，只剩引擎常量 constant:energy.gain.base；
#      该常量在 BICE 与原版的 common/script_constants 里都搜不到，属引擎硬编码，
#      其具体数值未能确认。一旦它为 0，除零结果按 32 位整数格式化再乘 100 显示，
#      就得到 2^32 量级的数字（4294967 与 2^32/1000 同量级）。
#      精确的浮点到整数回绕值未能从源码确认，此处只确认"零除 → 畸形大数"这一机制。
# 对比 GetEnergyDeficit 的正确做法：先 if check_variable = { energy_cost > 0 } 再除，
# 并把 deficit / deficit_factor 都 clamp 到 0..999999。
# 而 GetEnergySurplus（:1147-1182）仍然是无保护的 divide = max_energy_production，
# 只是把结果 clamp 掉，所以国家无产能时同样会出畸形百分比。
# 另外 energy_produced 在 _resources_scripted_effects.txt:4259 被
#   clamp_variable = { var = energy_produced max = energy_cost }
# 限制过，所以 "0" 这个产量值本身是合法的，问题只在分母。

# 十七、其余已知坑清单
# 解析：以下四条都是能在源码里指出具体行号的，移植时逐条对照。

# 坑一（负数结余）：GetIronCurrent 的两处 clamp 被注释掉
# 来源：common/scripted_localisation/BI_resources_scripted_localistion.txt:572、627

			#clamp_temp_variable = { var = t min = 0 }

# 解析：GetIronCurrent:572 与 GetBauxiteCurrent:627 都把"下限夹到 0"注释掉了。
# conversion_use 超过可用量时 t 会变成负数，资源带里的结余框就会显示负值而不是 0。
# 这是刻意的（要显示缺口）还是遗留，源码没有注释说明，未能确认。

# 坑二（未初始化显示 0）：数组项没写入时读取得 0
# 来源：history/units/_BI_array_generation.txt:2712-2721

	add_to_array = { global.resources = token:oil }
	add_to_array = { global.resources = token:aluminium }
	add_to_array = { global.resources = token:rubber }
	add_to_array = { global.resources = token:tungsten }
	add_to_array = { global.resources = token:steel }
	add_to_array = { global.resources = token:chromium }
	add_to_array = { global.resources = token:bauxite }
	add_to_array = { global.resources = token:coal }
	add_to_array = { global.resources = token:iron }
	add_to_array = { global.resources = token:food }

# 解析：global.resources 只有这 10 项，顺序即资源带的列序。它只决定"渲染几列"，
# 不提供数值；数值缺席时（新开档尚未跑过 update_resource_*）读取为 0，
# 于是整列显示 0 而不是空白。又因为格式码 [?x|0+] 带加号，0 会显示成 "+0"。

# 坑三（饼图零除）：prod = energy_produced - 200 被当作除数
# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:2553-2566

				set_temp_variable = { prod = energy_produced }
				subtract_from_temp_variable = { prod = 200 }
				set_temp_variable = { coal_ratio = energy_produced@coal }
				divide_temp_variable = { coal_ratio = prod }

# 解析：energy_produced 恰为 200 时 prod = 0，三处 divide 全部零除；
# 200 这个基数的语义源码未注明，未能确认。

# 坑四（命名与拼写）：源码里两处容易误"修"的字符串
# 来源：interface/_BI_misc_scripted_gui.gui:7952、7972

				name = "energy_cost"
				pdx_tooltip = ENERGY_PRODUCTION_TOOLIP

# 解析：energy_cost 这个文本框显示的是 Deficit；ENERGY_PRODUCTION_TOOLIP 少一个 L。
# 两者都与 loc 文件一一对应，改成"正确"拼写反而会断链。

# 十八、存储页：定义了但被关掉
# 来源：common/scripted_guis/BI_resources_scripted_gui.txt:2766-2794

	BI_storage_tab_window = {   
		context_type = player_context
		  
		window_name = "BI_storage_tab_container"
		parent_window_token = trade_tab 
		
		visible = {
			always = no
		}
		
		properties = {
			icon = {
				frame = global.storage_frame^i
			}
			filled = {
				frame = filled
			}
			active = {
				frame = active
			}
		}
		
		dynamic_lists = {
			storage_list = {
				array = global.storage 
				change_scope = yes  
				entry_container = "storage_tab_entry"
			}
		}

# 解析：仓储页挂在 trade_tab 上，但 visible 写死 always = no，等于永久隐藏。
# 它的数据仍然在跑：global.storage 与 global.storage_frame 由
# history/units/_BI_array_generation.txt:2560-2581 初始化（8 项：rubber/steel/aluminium/
# tungsten/chromium/bauxite/coal/iron），update_resource_storage
# （_resources_scripted_effects.txt:7125）每日更新。
# ui_only 版 BI_resource_conversion_ui_only_window（:1367-1373）也一样：
# 其 visible 整行被注释掉（#visible = { always = no }），靠 parent_scripted_gui
# 跟着 BI_resource_conversion_window 一起显示，作用是把
# global.<mat>_assigned_refineries 里的"假条目"画在真窗口之上，
# 形成一个透明的点击层。
# 结论：storage 页可以整页不搬（反正不可见），但 global.storage_frame 在资源带之外
# 仍被复用，不要因为看不到界面就删掉数组。

# 十九、贸易法案条与本地开采效率图标
# 来源：interface/_BI_misc_scripted_gui.gui:1080-1152

		containerWindowType = { 
			name = "resources_factor"
			position = { x = -585 y = -134 } #-585
			
			iconType = {
				name = "local_resources_icon"
				position = { x = 65 y = -16 }
				spriteType = "GFX_excavation1_medium"  
				scale = 0.4
			} 
			
			instantTextBoxType = { 
				name = "local_resources_effiency"
				position = { x = 95 y = -11 }
				text = "LOCAL_RESOURCES_TEXT"	
				maxWidth = 50 
			}
			instantTextBoxType = { 
				name = "local_resources_tt"
				position = { x = 62 y = -14 }
				text = ""	
				pdx_tooltip = "LOCAL_RESOURCES_TOOLTIP"
			}
		} 
		# ……
		containerWindowType = { 
			name = "trade_law"
			size = { width = 250 height = 35 }
			position = { x = 260 y = -115 }
			
			background = {
				name = "bg"
				spriteType = "GFX_tiled_decisions_bg_small"
			}
			instantTextBoxType = { 
				name = "name" 
				position = { x = 0 y = 9 }
				text = "[?sublaw@token:trade_laws.GetTokenLocalizedKey]"
				maxWidth = 250
			}
		}

# 来源：localisation/english/BI_scripted_gui_l_english.yml:152-153、1587

 LOCAL_RESOURCES_TEXT:0 "[?modifier@resources_factor|%0=+]"
 LOCAL_RESOURCES_TOOLTIP: "\n§YResource Extraction§!\n§gDoes not apply to Aluminium, Steel & Food.§!\n[!local_resources_icon_click]"
 TRADE_TAB_LAW_TOOLTIP: "[!law_click]"

# 来源：common/scripted_effects/new_modifier_tooltip_lists.txt:1637-1648

MTT_get_resource_efficiency_modifiers = {
	set_temp_variable = { original_value = modifier@resources_factor }
	if = {
		limit = {
			has_tech = excavation1
			
			set_temp_variable = { type = @TECH }
			set_temp_variable = { temp = 0.07 }
			subtract_from_temp_variable = { original_value = temp }
		}
		custom_effect_tooltip = GetTTIconExcavationItemp22070
	}
	# ……

# 解析：左上角的本地开采效率是纯 mod 实现：文本走 loc key LOCAL_RESOURCES_TEXT，
# 内容是 [?modifier@resources_factor|%0=+]——显示 resources_factor 修正的百分比，
# = 表示强制带符号、+ 表示正数加号。
# 鼠标悬停时 [!local_resources_icon_click] 展开 MTT_get_resource_efficiency_modifiers
# （BI_tab_view.txt:429-431 的 local_resources_icon_click 调它），
# 该效果从 modifier@resources_factor 起算，逐条扣掉 excavation1..4 各 0.07，
# 把剩下的部分当作"其它来源"逐项列成 custom_effect_tooltip，
# 也就是把开采科技加成与其它加成拆开展示。
# 中间的 trade_law 条读 [?sublaw@token:trade_laws.GetTokenLocalizedKey]，
# 即当前贸易法案名；点它触发 BI_tab_view.txt:420-427 的 law_click → show_ideas_tooltip。
# 注意 resources_factor 容器用了 position x=-585，是整个覆盖层里最靠左的元素之一。

# 二十、资源筛选行：一个被挪到负坐标的点击区
# 来源：interface/countrytradeview.gui:827-846

	containerWindowType = {
		name = "resources_filter_entry"
		position = { x = 0 y = -37 }
		size = { width = 50 height = 50 }
		clipping = no
		
		buttonType = {
			name = "background"
			position = {x=-1210 y=-20} #red:500 width
			quadTextureSprite ="GFX_TRADE_resource_btn"
			clicksound = click_checkbox
		}

		iconType = {
			name ="icon"
			spriteType = "GFX_resources_strip"
			position = { x= 26 y = 13 }
			alwaystransparent = yes
		}
	}

# 来源：interface/countrytradeview.gui:305-321

		containerWindowType = {
			name = "filters"
			position = { x = 3 y = 234 }	
			size = { width = 542 height = 100%% }
			clipping = yes
			 
			gridBoxType = {
				name = "resources_grid"
				position = { x = 0 y = 50 } 
				size = { width = 400 height = 100%% }
				slotsize = { width = 53 height = 40 }
				max_slots_horizontal = 30 
				max_slots_vertical = 1
				format = "UPPER_LEFT"
			}  
		}

# 解析：这是资源图标那一排筛选按钮的条目模板：一个背景按钮（clicksound =
# click_checkbox，说明是开关语义）+ 一个 GFX_resources_strip 图标。
# background 按钮的 position 被写成 {x=-1210 y=-20}，注释还留着 "#red:500 width"，
# 是把点击区向左外扩以覆盖整行的手工做法；裁剪靠父容器 clipping = yes 兜住。
# 注意 filters 容器里的 gridbox 也叫 resources_grid，与第八节 resources 容器里的同名——
# 两处是不同父容器下的独立 gridbox，别误以为是同一个。
# 筛选行只做"显示/隐藏某资源"。本页 gui 与 scripted gui 里没有找到任何列头排序的点击回调，
# 但也不能据此断言引擎层没有内置排序——排序究竟由谁提供，未能确认。

# 二十一、移植到 super kr 的最小集合
# 解析：按"少一个就白屏"的顺序排列，路径均相对 BICE 模组根目录。

# 1) 界面层（必须整份覆盖，不能追加）
#    interface/countrytradeview.gui          原版同名的改写版，六行表、resources_grid、
#                                            resources_info_entry、resources_filter_entry 都在这里
#    interface/_BI_misc_scripted_gui.gui     只需搬 trade_view_menu_container(1047-1776)、
#                                            resources_info_entry(731)、resources_filter_entry(827)、
#                                            BI_resource_conversion_container(6322)、
#                                            BI_energy_container(7899) 及其子容器
#    interface/general_stuff.gfx             GFX_resources_strip / GFX_missing_resources_strip
#                                            （均 24 帧）必须与 resources_strip.dds 一起替换
#
# 2) 脚本层（窗口与数据）
#    common/scripted_guis/BI_tab_view.txt                    BI_trade_view_menu(384-512)
#    common/scripted_guis/BI_resources_scripted_gui.txt      BI_resource_conversion_window(3)、
#      BI_resource_conversion_ui_only_window(1367)、BI_energy_window(1789)、
#      energy_production_chart(2440)、energy_consumption_chart(2599)、
#      BI_storage_tab_window(2766)
#    common/scripted_localisation/BI_resources_scripted_localistion.txt   注意文件名里
#      localistion 是源码拼写，改名会导致整个文件不被加载
#    common/dynamic_modifiers/1_BI_modifiers.txt             export_offset(87-92) 的动态修正
#    common/scripted_effects/_resources_scripted_effects.txt  update_resource_conversion_daily
#      (2383)、update_energy_daily(4215)、update_resource_production(4996)、
#      update_food_consumption(5432)、update_resource_storage(7125)
#    common/on_actions/_BI_on_actions.txt                    on_daily 的调用与 dirty 自增
#    history/units/_BI_array_generation.txt                  global.resources / global.storage
#      的初始化（instant_effect 段）
#
# 3) 必填变量（缺则整列显示 0 或负数）
#    resource_produced@<res> / resource_exported@<res> / resource_imported@<res>
#                                                          引擎侧，只需读取，全模组无写入
#    export_offset@coal / @iron / @bauxite / @food           mod 侧，需写入
#    conversion_use_@<res>、conversion_actual_use_@<res>     mod 侧，需写入
#    energy_produced、energy_cost、max_energy_production、
#      energy_production@coal/@fuel/@hydro、energy_gain、energy_hydro
#    ui_refinery、ui_energy_pie1、ui_energy_pie2             三个 dirty 计数器
#    ui_refinery_alert、ui_refinery_overlay                  能源页 glow 用
#    global.num_days                                         ui_refinery_overlay 的取值源
#    pie_chart（长度 100 的临时数组，渲染期生成，不入档）
#
# 4) 必填数组（顺序即 GUI 的列序，不可乱）
#    global.resources = { oil aluminium rubber tungsten steel chromium bauxite coal iron food }
#      （history/units/_BI_array_generation.txt:2712-2721）
#    global.storage / global.storage_frame（:2560-2581，storage 页与复用点需要）
#    global.refinery_assignments、global.<mat>_assigned_refineries（精炼厂页动态列表用）
#
# 5) 必填 loc key
#    TRADEVIEW_RES_PRODUCED / _IMPORTED / _EXPORTED / _SPECIAL_PROJECT /
#      _PRODUCTION_LINES / _SURPLUS           六行表头（原版 key，BICE 未改名）
#    LOCAL_RESOURCES_TEXT、LOCAL_RESOURCES_TOOLTIP、TRADE_TAB_LAW_TOOLTIP
#    GLOBAL_RESOURCE_EXPORT、GLOBAL_RESOURCE_IMPORT
#    t07996 / t0R4342 / t0Y7400               数值格式模板（绿 / 红 / 黄）
#    deficit0deficitfactor04814 / production0productionfactor04188 /
#      surplus0surplusfactor06691             能源页三个数字（含已知除零坑）
#    ENERGY_CONSUMPTION_TOOLTIP、ENERGY_PRODUCTION_TOOLIP（注意少一个 L）
#    Get<X>Produced / Get<X>Current / Get<X>Need / GetEnergy* / GetTextForRatio /
#      GetColorEnergy                         scripted loc 函数名，gui 按名调用，改名即断链
#
# 6) 必填 on_action 增量（最易漏，漏了界面不报错但数字不刷新）
#    on_daily 玩家分支里：update_resource_conversion_daily、update_energy_daily、
#      update_food_consumption、update_resource_storage
#    on_daily 末尾无条件：add_to_variable = { ui_energy_pie1 = 1 }、
#      add_to_variable = { ui_energy_pie2 = 1 }
#    点击类自增：BI_resources_scripted_gui.txt:115/136/149/318/381/394 的 ui_refinery 自增
#    min_export 变化检测：_BI_on_actions.txt:81-102，比对四个修正的加总与 last_min_export，
#      变化时触发 update_resource_assembly / update_resource_production
#    能源页告警：ui_refinery_alert 由 _resources_scripted_effects.txt:3006/3039/3459 维护
#
# 7) 移植时不要照抄的三处
#    - buttonText = "Refineries" / "Energy" 是硬编码英文，super kr 需要改成 loc key
#    - resources_grid 的 x = -86 与首列 x = -450 是相对原版 1078 宽父页调出来的，
#      目标页宽度不同必须重算，否则资源带错位或被裁
#    - GetEnergyProduction / GetEnergySurplus 的裸除法建议在移植版里补上
#      if check_variable = { max_energy_production > 0 } 分支，
#      不要继承 4294967% 这个坑
#
# 8) 可以整段不搬的部分
#    BI_storage_tab_window（visible 写死 always = no，永远不可见）
#    energy_consumption_chart 若不需要消耗侧饼图可省，但 energy_production_chart 的
#    100 项 properties 与 pie0_click_enabled 必须成对搬，缺一不成图
