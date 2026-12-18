;;; ==========================================================================
;;;  RQDIST.lsp   ·   矩形 / 图块 沿直线等距排布
;;;  平台 : AutoCAD 2010 及以上 (AutoLISP + DCL)
;;;  命令 : RQD  （三个字母，推荐）  也可用完整的 RQDIST
;;;  版本 : v2.5（丢丢工具集成版）
;;;  特点 : 单文件运行。界面(DCL)在运行时自动写入临时目录并加载，
;;;          不需要附带任何外部文件。
;;;
;;;  v2.5 标注精度修复（丢丢工具集成）
;;;    · 组模式单元宽不再用界面里四舍五入到 0.1 的 W/H，
;;;      生成时按图块包框全精度重算，链式标注与实际几何一致
;;;    · 独立模式 + 不旋转 + 斜线时，单元宽按沿线投影修正
;;;      （以前按包框宽排布，斜线上标注与实际空档对不上）
;;;    · 包框计算改四角变换，UCS 旋转时宽高不再算错
;;;    · 标注时 DIMDEC 至少 2 位小数（样式精度太低会显得"不准"），
;;;      DIMLFAC 不为 1 时在命令行提醒；链式标注外加一道总长标注便于核对
;;;    · 界面预演（rq:calc）与实际生成用同一套宽度修正，预演数字即生成数字
;;;
;;;  v2.4 新增
;;;    · 拖入 / APPLOAD 加载后自动询问「是否永久加载」，选"是"就写进
;;;      支持路径的 acaddoc.lsp，以后开图自动可用（标记块可整段删除取消）
;;;    · 新命令 RQDINSTALL 可随时重装 / 覆盖路径
;;;    · 由 acaddoc 自动加载时静默，不刷屏也不弹框
;;;
;;;  v2.3 修复
;;;    · 新增简写命令 RQD
;;;    · 示意图改为"累计边界取整 + 空档至少 1 格"，间距小也不会连成一片 #
;;;    · 数值行直接列出 单元宽 / 间距 / 两端
;;;    · 拾取基点后真正切到「自选基点」（以前只打印提示没切）
;;;
;;;  v2.1 修复
;;;    · 排布方案改为单选按钮 + 实时比例示意图（image_button 在本机不渲染，废弃）
;;;    · 中心对称偶数槽位出现"中间两块相同"的问题
;;;    · 自动标注从未生效：本机 CAD 上 (vl-catch-all-apply 'command ...) 会抛
;;;      "排序函数错误"，全部改走 lambda 包裹；顺带修掉末端空档漏标的问题
;;;    · 漏定义的 rq:pick-base（点"拾取基点"会直接报错）
;;;    · 自选基点改为垂直分量投影，任意角度直线都精确贴线
;;; ==========================================================================

(vl-load-com)

;; --------------------------------------------------------------------------
;; 0. 全局参数（跨对话框开关保持，重载本文件不会丢失）
;; --------------------------------------------------------------------------
(if (not *rq:w*)
  (setq *rq:w*      "700"
        *rq:h*      "270"
        *rq:g*      "200"
        *rq:n*      ""
        *rq:mode*   "A"
        *rq:group*  1
        *rq:rot*    1
        *rq:del*    0
        *rq:keep*   0
        *rq:align*  "C"
        *rq:bp*     nil
        *rq:autodim* 1
        *rq:dofs*   "0"
        *rq:dim*    0
        *rq:lay*    0
        *rq:dims*   nil
        *rq:lays*   nil
        *rq:blocks* nil
        *rq:line*   nil)
)

;; --------------------------------------------------------------------------
;; 1. 通用工具
;; --------------------------------------------------------------------------
(defun rq:wcs (p) (trans p 1 0))

;; 返回 (中心点 宽 高 xmin ymin xmax ymax)，均为当前 UCS 下的值
(defun rq:box-of (e / mn mx p1 p2 cs xs ys)
  (if (entget e)
    (progn
      (vla-getboundingbox (vlax-ename->vla-object e) 'mn 'mx)
      (setq p1 (vlax-safearray->list mn)
            p2 (vlax-safearray->list mx))
      ;; 包框是 WCS 轴对齐的；UCS 旋转时只变换两个对角点会算错宽高，
      ;; 必须四角都变换到 UCS 再取极值
      (setq cs (mapcar '(lambda (p) (trans p 0 1))
                       (list (list (car p1) (cadr p1) 0.0)
                             (list (car p2) (cadr p1) 0.0)
                             (list (car p2) (cadr p2) 0.0)
                             (list (car p1) (cadr p2) 0.0)))
            xs (mapcar 'car cs)
            ys (mapcar 'cadr cs))
      (list (list (/ (+ (apply 'min xs) (apply 'max xs)) 2.0)
                  (/ (+ (apply 'min ys) (apply 'max ys)) 2.0)
                  0.0)
            (- (apply 'max xs) (apply 'min xs))
            (- (apply 'max ys) (apply 'min ys))
            (apply 'min xs)
            (apply 'min ys)
            (apply 'max xs)
            (apply 'max ys)
      )
    )
  )
)

;; 多个块的合并包框
(defun rq:group-box (ens / b x0 y0 x1 y1 seen)
  (foreach e ens
    (if (setq b (rq:box-of e))
      (if seen
        (setq x0 (min x0 (nth 3 b)) y0 (min y0 (nth 4 b))
              x1 (max x1 (nth 5 b)) y1 (max y1 (nth 6 b)))
        (setq x0 (nth 3 b) y0 (nth 4 b)
              x1 (nth 5 b) y1 (nth 6 b) seen T)
      )
    )
  )
  (if seen
    (list (list (/ (+ x0 x1) 2.0) (/ (+ y0 y1) 2.0) 0.0)
          (- x1 x0) (- y1 y0))
  )
)

;; 块插入点（当前 UCS）
(defun rq:ins-of (e / d)
  (setq d (entget e))
  (if (assoc 10 d) (trans (cdr (assoc 10 d)) 0 1))
)

;; 单元表：(宽 高) 的列表
;;   组模式 = 只有一个单元（合并包框）；独立模式 = 每个块一个，按点选顺序
;; ang 为基准直线角度（可传 nil 表示水平）。
;; 不旋转排布时图块保持轴对齐，它在直线方向占的宽度是包框的投影
;; W|cos|+H|sin|，槽位与标注都必须按投影宽算，否则斜线上对不上。
(defun rq:units (W H ang / bs proj)
  (setq bs *rq:blocks*
        proj (and ang (= *rq:rot* 0) (> (abs ang) 1.0e-9)))
  (if (and bs (/= *rq:group* 1))
    (mapcar '(lambda (x / b wi hi)
               (setq b (rq:box-of x)
                     wi (cadr b)
                     hi (caddr b))
               (if proj
                 (setq wi (+ (* wi (abs (cos ang))) (* hi (abs (sin ang))))))
               (list (max wi 0.001) hi))
            bs)
    (list (list (max W 0.001) H))
  )
)

;; 槽位 i 取第几个单元：
;;   普通模式 -> 1,2,3,1,2,3... 循环
;;   中心对称 -> 以中点为起点向两侧 1,2,1,2...（奇数时 1 正好在正中间）
;; 槽位 i 取第几个单元（0 基）：
;;   普通模式 / 偶数个槽位 -> 1,2,1,2... 循环（相邻不重复）
;;   中心对称 + 奇数个槽位 -> 以中点为起点向两侧 1,2,1,2...（1 号正好居中）
;;   偶数槽位没有"正中间"，若强行居中会算出中间两个同号，故退化为普通循环
(defun rq:bidx (i n mode k)
  (if (and (= mode "C") (= (rem n 2) 1))
    (rem (fix (abs (- i (/ (1- n) 2.0)))) k)
    (rem i k)
  )
)

;; 在总长 L 内最多排几个（宽度按 1,2,1,2 循环取）
(defun rq:fit-cyc (L uws gap / n used w k)
  (setq k (length uws) n 0 used 0.0)
  (while (and (< n 2000)
              (progn
                (setq w (car (nth (rem n k) uws)))
                (<= (+ used (if (= n 0) 0.0 gap) w) (+ L 0.000001))))
    (setq used (+ used (if (= n 0) 0.0 gap) w)
          n    (1+ n))
  )
  n
)

;; 前 n 个槽位的宽度之和（按实际排布顺序累加）
(defun rq:sum-cyc (uws n mode / i s k)
  (setq k (length uws) i 0 s 0.0)
  (while (< i n)
    (setq s (+ s (car (nth (rq:bidx i n mode k) uws))))
    (setq i (1+ i))
  )
  s
)

;; 绘制矩形（当前 UCS，随直线角度）
(defun rq:mkrect (c w h a / hl hh p1 p2 p3 p4)
  (setq hl (/ w 2.0) hh (/ h 2.0)
        p1 (polar (polar c (+ a pi) hl) (- a (/ pi 2.0)) hh)
        p2 (polar (polar c a hl)      (- a (/ pi 2.0)) hh)
        p3 (polar (polar c a hl)      (+ a (/ pi 2.0)) hh)
        p4 (polar (polar c (+ a pi) hl) (+ a (/ pi 2.0)) hh))
  (command "_.pline" "_non" p1 "_non" p2 "_non" p3 "_non" p4 "_c")
)

;; 复制一份到目标位置（并可旋转）
(defun rq:place-one (e src dst ang / obj)
  (setq obj (vla-copy (vlax-ename->vla-object e)))
  (vla-move obj (vlax-3d-point (rq:wcs src)) (vlax-3d-point (rq:wcs dst)))
  (if (and (= *rq:rot* 1) (> (abs ang) 1.0e-9))
    (vla-rotate obj (vlax-3d-point (rq:wcs dst)) ang)
  )
  obj
)

;; 整体复制一组块
(defun rq:place-group (ens c ang / src)
  (setq src (car (rq:group-box ens)))
  (foreach e ens (rq:place-one e src c ang))
)

;; 整体移动一组块
(defun rq:move-group (ens c ang / src obj)
  (setq src (car (rq:group-box ens)))
  (foreach e ens
    (setq obj (vlax-ename->vla-object e))
    (vla-move obj (vlax-3d-point (rq:wcs src)) (vlax-3d-point (rq:wcs c)))
    (if (and (= *rq:rot* 1) (> (abs ang) 1.0e-9))
      (vla-rotate obj (vlax-3d-point (rq:wcs c)) ang)
    )
  )
)

;; 移动单个块（src -> dst，可旋转）
(defun rq:move-one (e src dst ang / obj)
  (setq obj (vlax-ename->vla-object e))
  (vla-move obj (vlax-3d-point (rq:wcs src)) (vlax-3d-point (rq:wcs dst)))
  (if (and (= *rq:rot* 1) (> (abs ang) 1.0e-9))
    (vla-rotate obj (vlax-3d-point (rq:wcs dst)) ang)
  )
)

;; --------------------------------------------------------------------------
;; 2. 选择与信息
;; --------------------------------------------------------------------------
(defun rq:src-label (/ b n)
  (if *rq:blocks*
    (progn
      (setq b (rq:group-box *rq:blocks*) n (length *rq:blocks*))
      (if b
        (strcat " " (itoa n) " 个（编号 1-" (itoa n) "） 包框 "
                (rtos (cadr b) 2 1) "×" (rtos (caddr b) 2 1))
        (strcat " " (itoa n) " 个")
      )
    )
    " 未选择（将直接绘制矩形）"
  )
)

(defun rq:line-label (/ p1 p2)
  (if *rq:line*
    (progn
      (setq p1 (car *rq:line*) p2 (cadr *rq:line*))
      (strcat " 已选  长 " (rtos (distance p1 p2) 2 2)
              "   角 " (rtos (* (/ (angle p1 p2) pi) 180.0) 2 1) "°")
    )
    " 未选择直线"
  )
)

(defun rq:auto-size (/ b)
  (if *rq:blocks*
    (progn
      (setq b (rq:group-box *rq:blocks*))
      (setq *rq:w* (rtos (cadr b) 2 4)
            *rq:h* (rtos (caddr b) 2 4))
    )
  )
)

;; 逐个点选：点选顺序就是 1、2、1、2 的编号顺序
;; 由实体名列表生成选择集（用于高亮）
(defun rq:ss-of (lst / ss)
  (setq ss (ssadd))
  (foreach e lst (if (entget e) (ssadd e ss)))
  ss
)

;; 选块：正常选择模式（拾取框 + 框选都支持），ESC 直接回界面
;; 只排除 LINE（避免误选基准直线本身），图块 / 多段线 / 圆 / 面域 等都能当源对象
(defun rq:pick-blocks (/ ss lst e i typ nm)
  (princ "\n选择源图块 / 图形：点选或拉框都行，回车结束（ESC 返回界面）")
  (setq ss (vl-catch-all-apply 'ssget (list '((0 . "~LINE")))))
  (cond
    ((vl-catch-all-error-p ss)
     (princ "\n[已取消选择，返回界面]"))
    ((null ss)
     (princ "\n未选择任何对象，保持原设置。"))
    (T
     (setq i 0 lst nil)
     (while (< i (sslength ss))
       (setq e (ssname ss i))
       (if (entget e)
         (progn
           (setq typ (cdr (assoc 0 (entget e)))
                 nm  (cdr (assoc 2 (entget e))))
           (if (or (null nm) (= nm "")) (setq nm typ))
           (setq lst (append lst (list e)))
           (princ (strcat "\n  第 " (itoa (length lst)) " 个：" nm
                          (if (= typ "INSERT") "" (strcat "（" typ "）"))))
         )
       )
       (setq i (1+ i))
     )
     (if lst
       (progn
         (setq *rq:blocks* lst)
         (rq:auto-size)
         (setq *rq:bp* nil)
         (sssetfirst nil (rq:ss-of lst))
         (princ (strcat "\n共 " (itoa (length lst)) " 个块（已高亮），编号 1.."
                        (itoa (length lst)) "。"))
       )
     )
    )
  )
)

(defun rq:pick-line (/ e ed p1 p2 pts)
  (setq e (car (entsel "\n选择基准直线: ")))
  (cond
    ((not e) (princ "\n已取消。"))
    (T
     (setq ed (entget e))
     (cond
       ((= (cdr (assoc 0 ed)) "LINE")
        (setq p1 (trans (cdr (assoc 10 ed)) 0 1)
              p2 (trans (cdr (assoc 11 ed)) 0 1))
        (setq *rq:line* (list p1 p2 e))
        (princ (strcat "\n已选直线，长度 " (rtos (distance p1 p2) 2 2)))
       )
       ((= (cdr (assoc 0 ed)) "LWPOLYLINE")
        (setq pts (mapcar 'cdr (vl-remove-if-not '(lambda (x) (= (car x) 10)) ed)))
        (if (> (length pts) 1)
          (progn
            (setq p1 (trans (car pts) 0 1)
                  p2 (trans (last pts) 0 1))
            (setq *rq:line* (list p1 p2 e))
            (princ (strcat "\n已选多段线（取首末点），长度 " (rtos (distance p1 p2) 2 2)))
          )
          (princ "\n多段线顶点不足。")
        )
       )
       (T (princ "\n请选择 LINE 或 LWPOLYLINE。"))
     )
    )
  )
)

;; 让用户在源图块/图形上点一个点作为「对齐基点」。
;; 记录该点相对源对象包框中心的偏移向量；排布时只按"垂直于直线"的分量补偿，
;; 沿线方向仍按槽位中心走（否则以左右边缘为基点时整排会平移半个单元）。
(defun rq:pick-base (/ b c p)
  (cond
    ((null *rq:blocks*)
     (princ "\n[RQDIST] 请先选择源图块 / 图形，再拾取基点。"))
    (T
     (setq b (rq:group-box *rq:blocks*))
     (cond
       ((null b) (princ "\n[RQDIST] 无法取得源对象包框。"))
       (T
        (setq c (car b))
        (princ "\n在源对象上点一下（可捕捉端点/中点/圆心），这个点将与基准直线贴合：")
        (setq p (vl-catch-all-apply
                  '(lambda (msg) (getpoint msg))
                  (list "\n拾取对齐基点: ")))
        (cond
          ((vl-catch-all-error-p p)
           (princ "\n[已取消拾取，返回界面]"))
          ((null p)
           (princ "\n[未拾取，保持原基点]"))
          (T
           (setq *rq:bp* (list (- (car p) (car c)) (- (cadr p) (cadr c))))
           ;; 拾取完必须真的切到「自选基点」，否则基点记了却不生效
           (setq *rq:align* "I")
           (princ (strcat "\n基点已记录：相对包框中心 dX = " (rtos (car *rq:bp*) 2 2)
                          "　dY = " (rtos (cadr *rq:bp*) 2 2)))
           (princ "\n已自动切到「自选基点」，生成时这个点会落在基准直线上。"))
        )
       )
     )
    )
  )
  (princ)
)

(defun rq:bp-label ()
  (if *rq:bp*
    (strcat " 基点 dX " (rtos (car *rq:bp*) 2 1) " dY " (rtos (cadr *rq:bp*) 2 1))
    " 基点 未拾取")
)

;; --------------------------------------------------------------------------
;; 3. 方案选择与预演
;;    说明：image_button + vector_image 在本机 CAD 上填充背景正常、矢量线不渲染，
;;    已彻底放弃图片方案。改为「单选按钮（选中状态一目了然）
;;    + 按真实比例的字符示意图（改数值即时重画）」，任何字体/版本都能显示。
;; --------------------------------------------------------------------------

;; --------------------------------------------------------------------------
;; 示意图：按真实比例画 |--####--####--| 这样一行
;;   # = 单元   - = 间距 / 两端空档   | = 直线两端
;;
;; 要点：字符宽度按"累计边界取整"分配，各段之和天然等于 total，不会超宽被裁掉；
;; 之后再把"宽度为 0 的空档"从最宽的单元那里借 1 个字符过来，
;; 保证任何间距都能看出来——否则间距小于一个字符时整行会连成一片 "#"。
;; --------------------------------------------------------------------------

(defun rq:rep (ch w / s)
  (setq s "")
  (repeat (max w 0) (setq s (strcat s ch)))
  s
)

;; 把列表第 idx 项的第二位加 d
(defun rq:lst-add (lst idx d / i out e)
  (setq i 0 out nil)
  (foreach e lst
    (setq out (cons (if (= i idx) (list (car e) (+ (cadr e) d)) e) out))
    (setq i (1+ i))
  )
  (reverse out)
)

(defun rq:bar-str (L uws n g start mode k / i i2 i3 x bi wi segs total out lst c prev b loop target best bw)
  (if (or (null uws) (<= L 0.0) (< n 1))
    ""
    (progn
      ;; 1. 段表：(类型 . 长度)，类型 1 = 单元，0 = 空档
      (setq segs nil x start i 0)
      (if (> start 1.0e-9) (setq segs (cons (list 0 start) segs)))
      (repeat n
        (setq bi (rq:bidx i n mode k)
              wi (car (nth bi uws)))
        (setq segs (cons (list 1 wi) segs))
        (setq x (+ x wi))
        (if (< (1+ i) n)
          (progn
            (setq segs (cons (list 0 (max g 0.0)) segs))
            (setq x (+ x g))
          )
        )
        (setq i (1+ i))
      )
      (if (> (- L x) 1.0e-9) (setq segs (cons (list 0 (- L x)) segs)))
      (setq segs (reverse segs))

      ;; 2. 累计边界取整 -> 每段字符数，总和必然 = total
      (setq total 66 c 0.0 prev 0 lst nil)
      (foreach s segs
        (setq c (+ c (cadr s)))
        (setq b (fix (+ 0.5 (* (/ c L) total))))
        (setq lst (cons (list (car s) (max (- b prev) 0)) lst))
        (setq prev b)
      )
      (setq lst (reverse lst))

      ;; 3. 宽度为 0 的空档：从最宽的单元借 1 个字符
      (setq loop T i 0)
      (while (and loop (< i 200))
        (setq loop nil i (1+ i) target nil i2 0)
        (foreach s lst
          (if (and (null target) (= (car s) 0) (< (cadr s) 1)) (setq target i2))
          (setq i2 (1+ i2))
        )
        (if target
          (progn
            (setq best nil bw 1 i3 0)
            (foreach s lst
              (if (and (= (car s) 1) (> (cadr s) bw)) (setq bw (cadr s) best i3))
              (setq i3 (1+ i3))
            )
            (if best
              (progn
                (setq lst (rq:lst-add lst best -1))
                (setq lst (rq:lst-add lst target 1))
                (setq loop T)
              )
            )
          )
        )
      )

      ;; 4. 输出
      (setq out "")
      (foreach s lst
        (setq out (strcat out (rq:rep (if (= (car s) 1) "#" "-") (cadr s))))
      )
      (strcat "|" out "|")
    )
  )
)

(defun rq:calc (/ L W H g N n e sumW uws mode k ang gb)
  (if (not *rq:line*)
    (progn
      (set_tile "txt_calc" "   预演：先选基准直线，此处实时显示数量与间距")
      (set_tile "txt_map" "")
    )
    (progn
      (setq L (distance (car *rq:line*) (cadr *rq:line*))
            ang (angle (car *rq:line*) (cadr *rq:line*))
            W (atof *rq:w*)
            H (atof *rq:h*)
            g (atof *rq:g*)
            N (atoi *rq:n*)
            mode *rq:mode*)
      ;; 组模式：W/H 按包框全精度，不用界面里四舍五入过的值
      (if (and *rq:blocks* (= *rq:group* 1) (setq gb (rq:group-box *rq:blocks*)))
        (setq W (cadr gb) H (caddr gb)))
      ;; 组模式 + 不旋转 + 斜线：沿线投影宽（与 rq:run 一致）
      (if (and *rq:blocks* (= *rq:group* 1) (= *rq:rot* 0) (> (abs ang) 1.0e-9))
        (setq W (+ (* W (abs (cos ang))) (* H (abs (sin ang))))))
      (if (<= W 0.0)
        (progn
          (set_tile "txt_calc" "   预演：请填写单元宽度 W")
          (set_tile "txt_map" "")
        )
        (progn
          (setq uws (rq:units W H ang)
                k   (length uws))
          (cond
            ((= mode "B")
             (setq n (rq:fit-cyc L uws (max g 0.0))))
            (T
             (setq n (if (> N 0) N (rq:fit-cyc L uws (max g 0.000001)))))
          )
          (if (< n 1)
            (progn
              (set_tile "txt_calc" "   预演：直线太短，一个也放不下")
              (set_tile "txt_map" "")
            )
            (progn
              (setq sumW (rq:sum-cyc uws n mode))
              (cond
                ((= mode "A")
                 (setq g (/ (- L sumW) (1+ n)) e g))
                ((= mode "B")
                 (setq e (/ (- L sumW (* (1- n) g)) 2.0)))
                (T
                 (if (<= g 0.0) (setq g (/ (- L sumW) (1+ n))))
                 (setq e (/ (- L sumW (* (1- n) g)) 2.0)))
              )
              (if (or (< g -0.000001) (< e -0.000001))
                (progn
                  (set_tile "txt_calc" "   预演：当前参数排不下，请减小数量 N 或间距 g")
                  (set_tile "txt_map" "")
                )
                (progn
                  (set_tile "txt_calc"
                    (strcat "   共 " (itoa n) " 个　单元宽 " (rtos (car (nth 0 uws)) 2 2)
                            "　间距 " (rtos g 2 2)
                            "　两端各 " (rtos e 2 2)))
                  (set_tile "txt_map"
                    (rq:bar-str L uws n (max g 0.0) (max e 0.0) mode k))
                )
              )
            )
          )
        )
      )
    )
  )
)

;; 选中标记：即使图片画不出来，也能看出当前选的是哪个方案
(defun rq:marks ()
  (set_tile "mbA" (if (= *rq:mode* "A") "1" "0"))
  (set_tile "mbB" (if (= *rq:mode* "B") "1" "0"))
  (set_tile "mbC" (if (= *rq:mode* "C") "1" "0"))
)

(defun rq:refresh ()
  (rq:marks)
  (rq:hint)
  (set_tile "txt_bp" (rq:bp-label))
  (set_tile "txt_dimhint" (rq:dimhint))
  (rq:calc)
)

;; 标注线偏移的自动值：单元半高 + 150，最少 200
(defun rq:auto-ofs (/ h)
  (setq h (atof *rq:h*))
  (max (+ (/ h 2.0) 150.0) 200.0)
)

;; 界面上实时显示"偏移"到底会标到哪儿、多远
(defun rq:dimhint (/ v)
  (setq v (atof *rq:dofs*))
  (if (< (abs v) 0.001)
    (strcat " 标注线偏移：自动 = " (rtos (rq:auto-ofs) 2 1)
            "（单元半高 + 150，填数字可手调，负数标到另一侧）")
    (strcat " 标注线偏移 " (rtos (abs v) 2 1)
            (if (> v 0.0) "（直线下侧 / 法向负侧）" "（直线上侧 / 法向正侧）")
            "，填 0 改为自动")
  )
)

(defun rq:hint ()
  (set_tile "txt_hint"
    (cond
      ((= *rq:mode* "A")
       " A  均分排满：按最小间距 g 求数量 N，首尾空档 = 间距，正好排满整根线")
      ((= *rq:mode* "B")
       " B  固定间距：中间间距恒为 g，剩余量 e 两端平均留空（e/2）")
      (T
       " C  中心对称：给定数量 N，关于直线中点左右对称，剩余量两端平均")
    )
  )
)

;; --------------------------------------------------------------------------
;; 4. 对话框
;; --------------------------------------------------------------------------
(defun rq:dcl-lines ()
  (list
    "rqdist : dialog { label = \"   矩形 / 图块 沿直线等距排布      RQDIST  \";"
    "  : column {"
    "    : boxed_column { label = \" 1  源对象 \";"
    "      : row {"
    "        : button { key = \"btn_pick\"; label = \" 选择图块/图形 < \"; width = 18; }"
    "        : button { key = \"btn_clr\"; label = \" 清空 \"; width = 6; }"
    "        : text { key = \"txt_src\"; label = \" 未选择（将直接绘制矩形）\"; width = 40; }"
    "      }"
    "      : toggle { key = \"tg_group\"; label = \" 多块合并为一组整体重复（取消勾选 = 按 1、2、1、2 循环） \"; }"
    "    }"
    "    : boxed_column { label = \" 2  基准直线 \";"
    "      : row {"
    "        : button { key = \"btn_line\"; label = \" 选择直线 < \"; width = 18; }"
    "        : text { key = \"txt_line\"; label = \" 未选择直线\"; width = 44; }"
    "      }"
    "    }"
    "    : boxed_column { label = \" 3  排布方案 \";"
    "      : row {"
    "        : radio_row {"
    "          : radio_button { key = \"mbA\"; label = \" A  均分排满 \"; }"
    "          : radio_button { key = \"mbB\"; label = \" B  固定间距 \"; }"
    "          : radio_button { key = \"mbC\"; label = \" C  中心对称 \"; }"
    "        }"
    "      }"
    "      : text { key = \"txt_map\"; label = \"\"; width = 70; }"
    "      : text { key = \"txt_calc\"; label = \"   预演：先选基准直线\"; width = 78; }"
    "      : row {"
    "        : edit_box { key = \"ed_w\"; label = \"宽 W\"; edit_width = 8; }"
    "        : edit_box { key = \"ed_h\"; label = \"高 H\"; edit_width = 8; }"
    "        : edit_box { key = \"ed_g\"; label = \"间距 g\"; edit_width = 8; }"
    "        : edit_box { key = \"ed_n\"; label = \"数量 N\"; edit_width = 6; }"
    "      }"
    "      : row {"
    "        : radio_row {"
    "          : radio_button { key = \"al_c\"; label = \" 中心 \"; }"
    "          : radio_button { key = \"al_b\"; label = \" 底边贴线 \"; }"
    "          : radio_button { key = \"al_i\"; label = \" 自选基点 \"; }"
    "        }"
    "        : button { key = \"btn_bp\"; label = \" 拾取基点 < \"; width = 13; }"
    "        : text { key = \"txt_bp\"; label = \" 基点 未拾取\"; width = 26; }"
    "      }"
    "      : text { key = \"txt_hint\"; label = \" A  均分排满\"; width = 78; }"
    "    }"
    "    : boxed_column { label = \" 4  生成后标注 \";"
    "      : row {"
    "        : toggle { key = \"tg_dim\"; label = \" 自动标注（单元宽 + 间距 + 两端） \"; }"
    "        : edit_box { key = \"ed_do\"; label = \" 标注线偏移 \"; edit_width = 8; }"
    "      }"
    "      : text { key = \"txt_dimhint\"; label = \" 偏移为正标在直线下侧，为负标在上侧，填 0 则按单元高度自动\"; width = 76; }"
    "      : row {"
    "        : text { label = \"样式\"; width = 5; }"
    "        : popup_list { key = \"pop_dim\"; width = 20; }"
    "        : text { label = \"   图层\"; width = 7; }"
    "        : popup_list { key = \"pop_lay\"; width = 20; }"
    "      }"
    "    }"
    "    : row {"
    "      : toggle { key = \"tg_rot\"; label = \" 按直线角度旋转 \"; }"
    "      : toggle { key = \"tg_del\"; label = \" 生成后删除原直线 \"; }"
    "      : toggle { key = \"tg_keep\"; label = \" 源对象原位保留 \"; }"
    "    }"
    "    : row {"
    "      : button { key = \"btn_run\"; label = \" 生  成 \"; is_default = true; width = 12; }"
    "      : button { key = \"btn_hide\"; label = \" 预  览 \"; width = 12; }"
    "      : button { key = \"btn_cancel\"; label = \" 取  消 \"; is_cancel = true; width = 12; }"
    "    }"
    "  }"
    "}"
  )
)

;; 每次都用全新的随机文件名写 DCL：
;; AutoCAD 会缓存已加载的 DCL 定义，同名文件改了内容可能仍沿用旧定义，
;; 导致 set_tile 撞上不存在的控件，表现为"对话框一闪就消失"。
(defun rq:write-dcl (lines / p f tmp)
  (setq tmp (getvar "TEMPPREFIX"))
  (setq p (if (and tmp (/= tmp ""))
            (vl-filename-mktemp "RQDIST" tmp ".dcl")
            (vl-filename-mktemp "RQDIST")))
  (if p
    (progn
      (setq f (open p "w"))
      (if f
        (progn
          (foreach s lines (write-line s f))
          (close f)
          p
        )
      )
    )
  )
)

(defun rq:dcl-file ()
  (rq:write-dcl (rq:dcl-lines))
)

;; 补齐全局变量（换版本后同一次 AutoCAD 会话里可能缺新变量，itoa nil 会直接报错）
(defun rq:ensure ()
  (if (null *rq:w*)     (setq *rq:w* "700"))
  (if (null *rq:h*)     (setq *rq:h* "270"))
  (if (null *rq:g*)     (setq *rq:g* "200"))
  (if (null *rq:n*)     (setq *rq:n* ""))
  (if (null *rq:mode*)  (setq *rq:mode* "A"))
  (if (null *rq:group*) (setq *rq:group* 1))
  (if (null *rq:rot*)   (setq *rq:rot* 1))
  (if (null *rq:del*)   (setq *rq:del* 0))
  (if (null *rq:keep*)  (setq *rq:keep* 0))
  (if (null *rq:align*)   (setq *rq:align* "C"))
  (if (null *rq:autodim*)(setq *rq:autodim* 1))
  (if (null *rq:dofs*)    (setq *rq:dofs* "0"))
  (if (null *rq:dim*)     (setq *rq:dim* 0))
  (if (null *rq:lay*)     (setq *rq:lay* 0))
  (if (null *rq:self*)    (setq *rq:self* rq:+self+))
)

(defun rq:check ()
  (cond
    ((not *rq:line*)
     (set_tile "txt_hint" " ！！请先点「选择直线」指定基准直线。")
     nil)
    ((and (null *rq:blocks*) (or (<= (atof *rq:w*) 0.0) (<= (atof *rq:h*) 0.0)))
     (set_tile "txt_hint" " ！！未选图块时，请填写宽 W 与高 H。")
     nil)
    ((and (= *rq:align* "I") (null *rq:bp*))
     (set_tile "txt_hint" " ！！当前是「自选基点」，请先点「拾取基点 <」在图上点一个点。")
     nil)
    (T T)
  )
)

;; 读取图形里的标注样式与图层；首次进界面时默认当前样式/当前图层
(defun rq:fill-lists (/ l nm i cur first)
  (setq first (null *rq:dims*))
  (setq *rq:dims* nil l (tblnext "DIMSTYLE" T))
  (while l
    (setq nm (cdr (assoc 2 l)))
    (if (and nm (/= nm "")) (setq *rq:dims* (append *rq:dims* (list nm))))
    (setq l (tblnext "DIMSTYLE"))
  )
  (if (or first (>= *rq:dim* (length *rq:dims*)))
    (progn
      (setq *rq:dim* 0 i 0 cur (getvar "DIMSTYLE"))
      (foreach x *rq:dims*
        (if (= (strcase x) (strcase cur)) (setq *rq:dim* i))
        (setq i (1+ i))
      )
    )
  )
  (setq *rq:lays* nil l (tblnext "LAYER" T))
  (while l
    (setq nm (cdr (assoc 2 l)))
    (if (and nm (/= nm "") (not (wcmatch nm "*|*")))
      (setq *rq:lays* (append *rq:lays* (list nm))))
    (setq l (tblnext "LAYER"))
  )
  (if (or first (>= *rq:lay* (length *rq:lays*)))
    (progn
      (setq *rq:lay* 0 i 0 cur (getvar "CLAYER"))
      (foreach x *rq:lays*
        (if (= (strcase x) (strcase cur)) (setq *rq:lay* i))
        (setq i (1+ i))
      )
    )
  )
)

;; 安全的 setvar：AutoCAD 会拒绝某些赋值（最典型的就是把 DIMSTYLE 设成 "Standard"，
;; 会直接抛「变量设置被拒绝」）。这里吞掉错误，保证标注流程不因此中断。
(defun rq:try-setvar (nm val / r)
  (setq r (vl-catch-all-apply '(lambda (a b) (setvar a b)) (list nm val)))
  (if (vl-catch-all-error-p r) nil T)
)

;; 画一段对齐标注。
;; 注意：本机 CAD(2022 / 24.1s LMS Tech) 上 (vl-catch-all-apply 'command (list ...))
;; 会抛出不可捕获的「排序函数错误: COMMAND」，导致标注整段被丢弃。
;; 必须用 lambda 包裹 command，并把参数作为 lambda 入参传入，才稳定可用。
(defun rq:dim1 (pa pb pm / r)
  (setq r (vl-catch-all-apply
            '(lambda (a b m) (command "_.dimaligned" "_non" a "_non" b "_non" m))
            (list pa pb pm)))
  (if (vl-catch-all-error-p r) nil T)
)

;; 生成后标注：起点端距 + 每个单元宽 + 每个间距 + 末端端距（完整链式）
(defun rq:draw-dims (p1 ang n g start uws mode k dofs L / i x wi a b mid oldlay olddim olddec cnt off)
  (setq oldlay (getvar "CLAYER")
        olddim (getvar "DIMSTYLE")
        olddec (getvar "DIMDEC")
        cnt 0)
  ;; 标注线到基准线的垂直距离：
  ;;   正数 = 法向负侧（直线在 X 轴时就是下侧）
  ;;   负数 = 另一侧
  ;;   0 或留空 = 按单元高度自动（半高 + 150，最少 200），避免压在图上
  (if (< (abs dofs) 0.001)
    (setq off (- (rq:auto-ofs)))
    (setq off (- dofs)))
  (if (and *rq:lays* (< *rq:lay* (length *rq:lays*)))
    (rq:try-setvar "CLAYER" (nth *rq:lay* *rq:lays*)))
  (if (and *rq:dims* (< *rq:dim* (length *rq:dims*)))
    (rq:try-setvar "DIMSTYLE" (nth *rq:dim* *rq:dims*)))
  ;; 样式小数位太少（如 0 位）时，123.46 会显示成 123，看着像标注不准；
  ;; 本次标注至少保留 2 位（形成样式替代，标完恢复系统变量）
  (if (< (getvar "DIMDEC") 2) (rq:try-setvar "DIMDEC" 2))
  ;; 测量比例因子不为 1 时显示值会被缩放，只提醒不强改（可能是有意设置）
  (if (> (abs (- (getvar "DIMLFAC") 1.0)) 1.0e-9)
    (princ (strcat "\n[RQDIST] 注意：当前标注样式 DIMLFAC="
                   (rtos (getvar "DIMLFAC") 2 4)
                   "，标注显示值按此比例缩放。")))
  ;; 起点端距
  (if (> start 0.001)
    (progn
      (setq a (polar p1 ang 0.0)
            b (polar p1 ang start)
            mid (polar (polar p1 ang (/ start 2.0)) (+ ang (/ pi 2.0)) off))
      (if (rq:dim1 a b mid) (setq cnt (1+ cnt)))
    )
  )
  (setq x start i 0)
  (repeat n
    (setq wi (car (nth (rq:bidx i n mode k) uws)))
    (setq a (polar p1 ang x)
          b (polar p1 ang (+ x wi))
          mid (polar (polar p1 ang (+ x (/ wi 2.0))) (+ ang (/ pi 2.0)) off))
    (if (rq:dim1 a b mid) (setq cnt (1+ cnt)))
    (setq x (+ x wi))
    (if (< (1+ i) n)
      (progn
        (setq a (polar p1 ang x)
              b (polar p1 ang (+ x g))
              mid (polar (polar p1 ang (+ x (/ g 2.0))) (+ ang (/ pi 2.0)) off))
        (if (rq:dim1 a b mid) (setq cnt (1+ cnt)))
      )
    )
    ;; 只有"块与块之间"才推进间距；最后一个单元之后不能推进，
    ;; 否则末端空档会被算没，末端那一段标注就漏掉了
    (if (< (1+ i) n) (setq x (+ x g)))
    (setq i (1+ i))
  )
  ;; 末端端距
  (if (> (- L x) 0.001)
    (progn
      (setq a (polar p1 ang x)
            b (polar p1 ang L)
            mid (polar (polar p1 ang (/ (+ x L) 2.0)) (+ ang (/ pi 2.0)) off))
      (if (rq:dim1 a b mid) (setq cnt (1+ cnt)))
    )
  )
  ;; 总长标注（链式标注外侧一道）：链上各段之和应等于它，便于核对精度
  (setq a (polar p1 ang 0.0)
        b (polar p1 ang L)
        mid (polar (polar p1 ang (/ L 2.0)) (+ ang (/ pi 2.0))
                   (+ off (if (>= off 0.0) 1.0 -1.0)
                          (max 300.0 (* (abs off) 0.6)))))
  (if (rq:dim1 a b mid) (setq cnt (1+ cnt)))
  (rq:try-setvar "CLAYER" oldlay)
  (rq:try-setvar "DIMSTYLE" olddim)
  (rq:try-setvar "DIMDEC" olddec)
  cnt
)

(defun rq:save ()
  (setq *rq:w*     (get_tile "ed_w")
        *rq:h*     (get_tile "ed_h")
        *rq:g*     (get_tile "ed_g")
        *rq:n*     (get_tile "ed_n")
        ;; 方案也从单选按钮读一次，避免"改完方案立刻点生成"时状态不同步
        *rq:mode*  (cond ((= (get_tile "mbB") "1") "B")
                         ((= (get_tile "mbC") "1") "C")
                         (T "A"))
        *rq:group* (atoi (get_tile "tg_group"))
        *rq:rot*   (atoi (get_tile "tg_rot"))
        *rq:del*   (atoi (get_tile "tg_del"))
        *rq:keep*  (atoi (get_tile "tg_keep"))
        *rq:align* (cond ((= (get_tile "al_b") "1") "B")
                         ((= (get_tile "al_i") "1") "I")
                         (T "C"))
        *rq:autodim* (atoi (get_tile "tg_dim"))
        *rq:dofs*    (get_tile "ed_do")
        *rq:dim*     (atoi (get_tile "pop_dim"))
        *rq:lay*     (atoi (get_tile "pop_lay")))
  T
)

(defun rq:init-dialog ()
  (set_tile "ed_w" *rq:w*)
  (set_tile "ed_h" *rq:h*)
  (set_tile "ed_g" *rq:g*)
  (set_tile "ed_n" *rq:n*)
  (set_tile "tg_group" (itoa *rq:group*))
  (set_tile "tg_rot"   (itoa *rq:rot*))
  (set_tile "tg_del"   (itoa *rq:del*))
  (set_tile "tg_keep"  (itoa *rq:keep*))
  (set_tile "al_c" (if (= *rq:align* "C") "1" "0"))
  (set_tile "al_b" (if (= *rq:align* "B") "1" "0"))
  (set_tile "al_i" (if (= *rq:align* "I") "1" "0"))
  (set_tile "txt_src"  (rq:src-label))
  (set_tile "txt_line" (rq:line-label))
  (rq:fill-lists)
  (start_list "pop_dim")
  (foreach x *rq:dims* (add_list x))
  (end_list)
  (set_tile "pop_dim" (itoa *rq:dim*))
  (start_list "pop_lay")
  (foreach x *rq:lays* (add_list x))
  (end_list)
  (set_tile "pop_lay" (itoa *rq:lay*))
  (set_tile "tg_dim" (itoa *rq:autodim*))
  (set_tile "ed_do" *rq:dofs*)
  (set_tile "txt_bp" (rq:bp-label))
  (rq:refresh)
)

;; --------------------------------------------------------------------------
;; 5. 核心排布计算 + 生成
;; --------------------------------------------------------------------------
(defun rq:run (/ p1 p2 ang L W H g N n res e start sumW uws k mode al gb
                 x i bi be wi hh c dst src acad doc oldcmd errobj dimcnt dp dr)
  (cond
    ((not *rq:line*)
     (princ "\n[RQDIST] 尚未选择基准直线。"))
    ((and (null *rq:blocks*) (or (<= (atof *rq:w*) 0.0) (<= (atof *rq:h*) 0.0)))
     (princ "\n[RQDIST] 未选图块时，必须填写 宽 W 与 高 H。"))
    (T
     (setq p1  (car *rq:line*)
           p2  (cadr *rq:line*)
           ang (angle p1 p2)
           L   (distance p1 p2)
           W   (atof *rq:w*)
           H   (atof *rq:h*)
           g   (atof *rq:g*)
           N   (atoi *rq:n*)
           mode *rq:mode*
           al   *rq:align*)

     ;; 组模式：W/H 按合并包框全精度重算。
     ;; 界面 W/H 是显示值（曾四舍五入到 0.1），拿它排布会让槽位、
     ;; 间距、链式标注与实际图块边缘逐个累积偏差——标注"不准"的主因。
     (if (and *rq:blocks* (= *rq:group* 1))
       (progn
         (setq gb (rq:group-box *rq:blocks*))
         (if gb (setq W (cadr gb) H (caddr gb)))))
     ;; 单元表：组模式只有 1 个单元（合并包框）；独立模式每块一个，顺序就是点选顺序
     (if (and *rq:blocks* (= *rq:group* 1) (= *rq:rot* 0) (> (abs ang) 1.0e-9))
       (setq W (+ (* W (abs (cos ang))) (* H (abs (sin ang))))))
     (setq uws (rq:units W H ang)
           k   (length uws))

     (setq res
       (cond
         ;; ---- A 均分排满：g = (L - 各单元宽之和) / (N+1) ----
         ((= mode "A")
          (if (> N 0)
            (setq n N)
            (setq n (rq:fit-cyc L uws (max g 0.000001)))
          )
          (if (< n 1) (setq n 1))
          (setq sumW (rq:sum-cyc uws n mode))
          (if (> sumW L)
            nil
            (progn
              (setq g (/ (- L sumW) (1+ n)))
              (list n g g sumW))
          )
         )
         ;; ---- B 固定间距：N 最大，余量两端均分 ----
         ((= mode "B")
          (setq n (rq:fit-cyc L uws (max g 0.0)))
          (if (< n 1)
            nil
            (progn
              (setq sumW (rq:sum-cyc uws n mode)
                    e    (- L sumW (* (1- n) g)))
              (list n g (/ e 2.0) sumW))
          )
         )
         ;; ---- C 中心对称：给定 N，关于中点对称，1 号落在正中间 ----
         (T
          (if (< N 1)
            (setq N (rq:fit-cyc L uws (max g 0.000001)))
          )
          (setq n N)
          (if (< n 1)
            nil
            (progn
              (setq sumW (rq:sum-cyc uws n mode))
              (if (<= g 0.0) (setq g (/ (- L sumW) (1+ n))))
              (setq e (- L sumW (* (1- n) g)))
              (if (< e -0.000001)
                nil
                (list n g (/ e 2.0) sumW))
            )
          )
         )
       )
     )

     (if (null res)
       (princ "\n[RQDIST] 直线太短或参数不合理，放不下任何单元。")
       (progn
         (setq n     (car res)
               g     (cadr res)
               start (caddr res))

         (setq acad (vlax-get-acad-object)
               doc  (if acad (vla-get-activedocument acad)))
         (if doc (vla-startundomark doc))
         (setq oldcmd (getvar "CMDECHO"))
         (setvar "CMDECHO" 0)

         (setq errobj
           (vl-catch-all-apply
             '(lambda ()
                (setq x start i 0)
                (repeat n
                  (setq bi (rq:bidx i n mode k)
                        wi (car (nth bi uws))
                        hh (cadr (nth bi uws)))
                  ;; 槽位中心落在直线上
                  (setq c (polar p1 ang (+ x (/ wi 2.0))))
                  ;; 底边贴线：沿直线垂线抬半个单元高
                  (if (and (= al "B") (> hh 0.0))
                    (setq c (polar c (+ ang (/ pi 2.0)) (/ hh 2.0)))
                  )
                  ;; 自选基点：只按"垂直于直线的偏移分量"决定贴线位置，
                  ;; 沿线方向仍按槽位中心排布。
                  ;; （按点→中心做全矢量补偿会让整排平移半个单元；只取垂足分量才对
                  ;;   任意角度的直线都成立，斜线上也不会跑位。）
                  (if (and (= al "I") *rq:bp*)
                    (progn
                      (setq dp (+ (* (car *rq:bp*) (- (sin ang)))
                                  (* (cadr *rq:bp*) (cos ang))))
                      (setq c (polar c (+ ang (/ pi 2.0)) (- dp)))
                    )
                  )
                  (setq dst c)
                  (cond
                    ((null *rq:blocks*)
                     (rq:mkrect dst wi H ang))
                    ((and (= *rq:group* 1) (= i 0) (= *rq:keep* 0))
                     (rq:move-group *rq:blocks* dst ang))
                    ((= *rq:group* 1)
                     (rq:place-group *rq:blocks* dst ang))
                    (T
                     (setq be (nth bi *rq:blocks*))
                     (setq src (car (rq:box-of be)))
                     (if (and (= i 0) (= *rq:keep* 0))
                       (rq:move-one be src dst ang)
                       (rq:place-one be src dst ang))
                    )
                  )
                  (setq x (+ x wi g)
                        i (1+ i))
                )
             )
           )
         )

         (setq dimcnt 0)
         (if (and (= *rq:autodim* 1) (> n 0))
           (progn
             (setq dr (vl-catch-all-apply
                        '(lambda ()
                           (rq:draw-dims p1 ang n g start uws mode k (atof *rq:dofs*) L))
                        nil))
             (if (vl-catch-all-error-p dr)
               (princ (strcat "\n[RQDIST] 标注失败（图形照常生成）: "
                              (vl-catch-all-error-message dr)))
               (setq dimcnt dr))
           )
         )

         (setvar "CMDECHO" oldcmd)
         (if doc (vla-endundomark doc))

         (if (vl-catch-all-error-p errobj)
           (princ (strcat "\n[RQDIST] 执行中断: "
                          (vl-catch-all-error-message errobj)))
         )

         (if (and (= *rq:del* 1) (caddr *rq:line*))
           (progn
             (entdel (caddr *rq:line*))
             (setq *rq:line* nil)
           )
         )

         (princ
           (strcat "\n[RQDIST] 完成  |  直线长 " (rtos L 2 2)
                   "  |  单元宽 " (rtos (car (nth 0 uws)) 2 2)
                   (if (> k 1) (strcat " 等 " (itoa k) " 种") "")
                   "  |  数量 " (itoa n)
                   "  |  间距 " (rtos g 2 2)
                   "  |  两端空档 " (rtos start 2 2)
                   (if (> dimcnt 0)
                     (strcat "  |  标注 " (itoa dimcnt) " 段")
                     "  | 未标注")))
       )
     )
    )
  )
  (princ)
)

;; 预览：按当前参数把结果真画出来，看完擦掉，再回界面继续调参数
(defun rq:do-preview (/ e0 e lst oldkeep olddel oldcmd)
  (cond
    ((or (null *rq:line*)
         (and (null *rq:blocks*) (<= (atof *rq:w*) 0.0)))
     (princ "\n[RQDIST] 预览前请先选好源对象和基准直线。"))
    (T
     (setq oldkeep *rq:keep* olddel *rq:del* oldcmd (getvar "CMDECHO"))
     (setq *rq:keep* 1 *rq:del* 0)
     (setq e0 (entlast))
     (setvar "CMDECHO" 0)
     (vl-catch-all-apply 'rq:run '())
     (setvar "CMDECHO" oldcmd)
     (setq *rq:keep* oldkeep *rq:del* olddel)
     ;; 收集本次新建的实体
     (setq lst nil e e0)
     (while (setq e (entnext e)) (setq lst (cons e lst)))
     (if lst
       (progn
         (princ "\n[RQDIST] 预览已画出，可滚轮缩放、中键平移查看。")
         (princ "\n          按回车（或点一下）结束预览并回到界面，按 ESC 也可以。")
         (vl-catch-all-apply
           '(lambda (msg) (getpoint msg))
           (list "\n结束预览并返回界面: "))
         ;; 用 entdel 逐个删：ESC 之后 command 不可用，但 entdel 照常工作，
         ;; 这样无论怎么退出预览，预览图形一定会被清理掉
         (foreach e lst (if (entget e) (entdel e)))
         (princ "\n预览已清除，可继续调整参数。")
       )
       (princ "\n[RQDIST] 没能生成预览，检查直线长度与参数。")
     )
    )
  )
  (princ)
)

;; --------------------------------------------------------------------------
;; 6. 主命令
;; --------------------------------------------------------------------------
(defun c:RQDIST (/ dclfile dclid r done ierr)
  (rq:ensure)
  (setq dclfile (rq:dcl-file))
  (cond
    ((not dclfile)
     (princ "\n[RQDIST] 无法在临时目录写入界面文件，请检查 %TEMP% 权限。"))
    ((null (setq dclid (load_dialog dclfile)))
     (princ (strcat "\n[RQDIST] load_dialog 失败，界面文件：" dclfile)))
    (T
     (setq done nil)
     (while (not done)
       (if (not (new_dialog "rqdist" dclid))
         (progn
           (princ "\n[RQDIST] new_dialog 失败：DCL 里没有 rqdist 或某个控件定义有误。")
           (setq done T)
         )
         (progn
           (setq ierr (vl-catch-all-apply 'rq:init-dialog '()))
           (if (vl-catch-all-error-p ierr)
             (princ (strcat "\n[RQDIST] 初始化出错: "
                            (vl-catch-all-error-message ierr)))
           )
           (action_tile "btn_pick" "(rq:save) (done_dialog 2)")
           (action_tile "btn_clr"  "(setq *rq:blocks* nil) (set_tile \"txt_src\" (rq:src-label))")
           (action_tile "btn_line" "(rq:save) (done_dialog 3)")
           (action_tile "mbA"      "(setq *rq:mode* \"A\") (rq:refresh)")
           (action_tile "mbB"      "(setq *rq:mode* \"B\") (rq:refresh)")
           (action_tile "mbC"      "(setq *rq:mode* \"C\") (rq:refresh)")
           (action_tile "ed_w"     "(rq:save) (rq:refresh)")
           (action_tile "ed_h"     "(rq:save) (rq:refresh)")
           (action_tile "ed_g"     "(rq:save) (rq:refresh)")
           (action_tile "ed_n"     "(rq:save) (rq:refresh)")
           (action_tile "ed_do"    "(rq:save) (rq:refresh)")
           (action_tile "btn_run"  "(if (and (rq:save) (rq:check)) (done_dialog 4))")
           (action_tile "btn_hide"   "(rq:save) (done_dialog 5)")
           (action_tile "btn_bp"     "(rq:save) (done_dialog 6)")
           (action_tile "btn_cancel" "(done_dialog 1)")
           (setq r (start_dialog))
           (cond
             ((= r 2) (rq:pick-blocks))
             ((= r 3) (rq:pick-line))
             ((= r 4) (setq done T) (rq:run))
             ((= r 5) (rq:do-preview))
             ((= r 6) (rq:pick-base))
             (T
              (if (and r (/= r 1))
                (princ (strcat "\n[RQDIST] 对话框异常关闭，返回码 " (itoa r)
                               "（-1 通常是控件调用出错）。"))
              )
              (setq done T))
           )
         )
       )
     )
     (unload_dialog dclid)
     (vl-catch-all-apply 'vl-file-delete (list dclfile))
    )
  )
  (princ)
)

;; 排障用：只把界面文件写出来并打印路径，方便单独检查 DCL
(defun c:RQDCL (/ p)
  (rq:ensure)
  (if (setq p (rq:dcl-file))
    (princ (strcat "\n[RQDCL] 界面文件：" p "  （可用记事本打开检查）"))
    (princ "\n[RQDCL] 写入失败，请检查 %TEMP% 权限。")
  )
  (princ)
)

;; --------------------------------------------------------------------------
;; 6.5 永久加载（拖入 / APPLOAD 时自动询问）
;;     原理：在支持路径里的 acaddoc.lsp 中写入一段带标记的 load 语句，
;;     每次开图 AutoCAD 会自动执行 acaddoc.lsp，于是插件自动可用。
;;     标记段可整段删除来取消，重装不会重复写入。
;; --------------------------------------------------------------------------

;; 本文件所在位置（拖入加载时拿不到自身路径，所以写死在这里）。
;; 如果把文件夹挪了位置：改这一行，或运行 RQDINSTALL 时按提示重新定位。
(setq rq:+self+ "C:/Users/chenc/Desktop/CAD-RQDIST/RQDIST.lsp")
(if (null *rq:self*) (setq *rq:self* rq:+self+))

;; 按分隔符切字符串
(defun rq:split (s sep / i n c sub lst)
  (setq i 1 n (strlen s) sub "" lst nil)
  (while (<= i n)
    (setq c (substr s i 1))
    (if (= c sep)
      (progn (setq lst (cons sub lst)) (setq sub ""))
      (setq sub (strcat sub c))
    )
    (setq i (1+ i))
  )
  (reverse (cons sub lst))
)

;; 写入 acaddoc.lsp 的那一段（单一来源：安装和自检都用它）
(defun rq:block-lines ()
  (list
    ";;; ==RQDIST-AUTOLOAD-BEGIN==  (由 RQDIST 自动写入；删掉本段即取消永久加载)"
    ";;; RQDIST - 矩形 / 图块 沿直线等距排布   命令：RQD"
    (strcat "(if (findfile \"" *rq:self* "\")")
    "  (progn"
    "    (setq *rq:silent* T)"
    (strcat "    (load \"" *rq:self* "\")")
    "    (setq *rq:silent* nil)"
    "  )"
    ")"
    ";;; ==RQDIST-AUTOLOAD-END=="
  )
)

;; 是否已经设成永久加载
(defun rq:installed-p (/ p f line found)
  (setq p (findfile "acaddoc.lsp"))
  (if p
    (progn
      (setq f (open p "r"))
      (if f
        (progn
          (while (setq line (read-line f))
            (if (wcmatch (strcase line) "*RQDIST*") (setq found T))
          )
          (close f)
        )
      )
      found
    )
  )
)

;; 找到（或挑一个可写的）acaddoc.lsp 路径
(defun rq:autoload-path (/ p dirs d f)
  (cond
    ((setq p (findfile "acaddoc.lsp")) p)
    (T
     (setq dirs (rq:split (getvar "ACADPREFIX") ";"))
     (foreach d dirs
       (if (and (null p) (> (strlen d) 3) (vl-file-directory-p d))
         (progn
           (setq f (open (strcat d "/acaddoc.lsp") "a"))
           (if f
             (progn (close f) (setq p (strcat d "/acaddoc.lsp")))
           )
         )
       )
     )
     p)
  )
)

;; 摘掉旧的标记段（重装时不产生重复）
(defun rq:strip-block (p / f line out inblk)
  (if (and p (findfile p))
    (progn
      (setq f (open p "r"))
      (if f
        (progn
          (setq out nil inblk nil)
          (while (setq line (read-line f))
            (cond
              ((wcmatch (strcase line) "*==RQDIST-AUTOLOAD-BEGIN==*")
               (setq inblk T))
              (inblk
               (if (wcmatch (strcase line) "*==RQDIST-AUTOLOAD-END==*")
                 (setq inblk nil)))
              (T (setq out (cons line out)))
            )
          )
          (close f)
          (setq f (open p "w"))
          (if f
            (progn
              (foreach line (reverse out) (write-line line f))
              (close f)
              T
            )
          )
        )
      )
    )
  )
)

(defun rq:append-block (p / f)
  (setq f (open p "a"))
  (if f
    (progn
      (write-line "" f)
      (foreach line (rq:block-lines) (write-line line f))
      (close f)
      T
    )
  )
)

;; 询问框
(defun rq:inst-dcl-lines ()
  (list
    "rqinst : dialog { label = \"   RQDIST 安装 \";"
    "  : text { label = \" RQDIST 加载成功，命令：RQD（或 RQDIST）\"; }"
    "  : text { label = \"\"; }"
    "  : text { label = \" 是否设为永久加载？\"; }"
    "  : text { label = \" 设置后每次打开 / 新建图形都会自动加载，不用再 APPLOAD。\"; }"
    "  : text { label = \"\"; }"
    "  : row {"
    "    : button { key = \"yes\"; label = \" 是，永久加载 \"; is_default = true; width = 18; }"
    "    : button { key = \"no\"; label = \" 否，仅本次 \"; is_cancel = true; width = 18; }"
    "  }"
    "}"
  )
)

;; 真正执行安装
(defun rq:install-now (/ p)
  (cond
    ((not (findfile *rq:self*))
     (princ "\n[RQDIST] 找不到自身文件，请手动定位 RQDIST.lsp：")
     (setq p (getfiled "定位 RQDIST.lsp" "" "lsp" 0))
     (if p (setq *rq:self* p))
     (if p (rq:install-now) (princ "\n[RQDIST] 已跳过永久加载。")))
    (T
     (setq p (rq:autoload-path))
     (cond
       ((null p)
        (princ "\n[RQDIST] 没找到可写的支持目录，无法自动安装。")
        (princ "\n          请手动在 acaddoc.lsp 里加一行 (load \"RQDIST.lsp\")"))
       (T
        (rq:strip-block p)
        (if (rq:append-block p)
          (progn
            (princ (strcat "\n[RQDIST] 已设为永久加载，写入：" p))
            (if (equal (strcase (findfile "acaddoc.lsp")) (strcase p))
              (princ "\n[RQDIST] 下次打开图形起自动生效，命令 RQD。")
              (princ (strcat "\n[RQDIST] 注意：CAD 目前优先读取的是 "
                             (findfile "acaddoc.lsp") "，本段可能不生效。")))
          )
          (princ "\n[RQDIST] 写入失败，检查该文件是否只读。")
        )))
     ))
  (princ)
)

;; 弹框询问 -> 是就装
(defun rq:ask-install (/ p dclid ans bad)
  (setq p (rq:write-dcl (rq:inst-dcl-lines)))
  (if p
    (progn
      (setq dclid (load_dialog p))
      (if (and dclid (new_dialog "rqinst" dclid))
        (progn
          (action_tile "yes" "(done_dialog 1)")
          (action_tile "no"  "(done_dialog 0)")
          (setq ans (start_dialog))
        )
        (setq bad T)
      )
      (if dclid (unload_dialog dclid))
      (vl-catch-all-apply 'vl-file-delete (list p))
    )
    (setq bad T)
  )
  ;; 对话框弹不出来（极少数环境）就退回命令行提问，别静默失败
  (if bad
    (progn
      (initget "Y N")
      (setq ans (getkword "\n[RQDIST] 是否设为永久加载（以后开图自动可用）？[Y 是 / N 否] <Y>: "))
      (if (member ans '("N" "n")) (setq ans 0) (setq ans 1))
    )
  )
  (if (= ans 1) (rq:install-now))
  (princ)
)

;; 随时可用的手动入口
(defun c:RQDINSTALL ()
  (rq:ensure)
  (if (rq:installed-p)
    (princ "\n[RQDIST] 当前已是永久加载状态，重新确认会覆盖为当前路径。")
  )
  (rq:ask-install)
  (princ)
)

;; --------------------------------------------------------------------------
;; 7. 命令入口
;;    RQDIST 是完整命令名；RQD 是三个字母的简写，日常用这个就够。
;;    想换成别的三个字母，把下面的 c:RQD 改名即可（别和 CAD 自带命令重名）。
;; --------------------------------------------------------------------------
(defun c:RQD ()
  (c:RQDIST)
)

;; 手工加载（拖入 / APPLOAD）时：给一行反馈，并问一次是否永久加载。
;; 由 acaddoc.lsp 自动加载时 *rq:silent* = T，既不刷屏也不弹框。
(if (not *rq:silent*)
  (progn
    (princ "\nRQDIST 已加载。命令：RQD（或 RQDIST）")
    (if (not (rq:installed-p))
      (vl-catch-all-apply 'rq:ask-install nil))
  )
)
(princ)