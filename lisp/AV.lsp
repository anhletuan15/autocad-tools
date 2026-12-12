(defun c:AV (/ ss refVp ent obj pickedPt center w h 
               refLeft refRight refTop refBottom 
               distLeft distRight distTop distBottom 
               minDist alignMode targetVal i vp objVp)
  (vl-load-com)

  ;; 1. Chọn tập hợp Viewport
  (prompt "\nChọn các khung Viewport cần dóng hàng:")
  (setq ss (ssget '((0 . "VIEWPORT"))))
  (if (not ss) (progn (princ "\nKhông chọn được Viewport nào.") (exit)))

  ;; 2. Chọn Viewport chuẩn
  (setq refVp (entsel "\nClick vào CẠNH của 1 khung Viewport để làm chuẩn: "))
  (if (not refVp) (exit))
  
  (setq ent (car refVp)
        pickedPt (cadr refVp)
        obj (vlax-ename->vla-object ent))

  ;; Kiểm tra nếu là Viewport (không tính Viewport bao Layout)
  (if (or (/= (vla-get-ObjectName obj) "AcDbViewport")
          (= (vla-get-ViewportOn obj) :vlax-false))
    (progn (princ "\nĐối tượng không phải là Viewport hợp lệ!") (exit)))

  ;; 3. Xác định cạnh được click
  (setq center (vlax-safearray->list (vlax-variant-value (vla-get-Center obj)))
        w (vla-get-Width obj)
        h (vla-get-Height obj)
        refLeft (- (car center) (/ w 2.0))
        refRight (+ (car center) (/ w 2.0))
        refTop (+ (cadr center) (/ h 2.0))
        refBottom (- (cadr center) (/ h 2.0)))

  (setq distLeft (abs (- (car pickedPt) refLeft))
        distRight (abs (- (car pickedPt) refRight))
        distTop (abs (- (cadr pickedPt) refTop))
        distBottom (abs (- (cadr pickedPt) refBottom))
        minDist (min distLeft distRight distTop distBottom))

  (cond
    ((= minDist distLeft) (setq alignMode "TRÁI" targetVal refLeft))
    ((= minDist distRight) (setq alignMode "PHẢI" targetVal refRight))
    ((= minDist distTop) (setq alignMode "TRÊN" targetVal refTop))
    ((= minDist distBottom) (setq alignMode "DƯỚI" targetVal refBottom)))

  ;; 4. Di chuyển các Viewport trong tập hợp
  (setq i 0)
  (repeat (sslength ss)
    (setq vp (ssname ss i)
          objVp (vlax-ename->vla-object vp))
    
    ;; Bỏ qua Viewport toàn cục (ID 1 trong .NET tương ứng với việc kiểm tra trạng thái)
    (if (/= (vla-get-DisplayLocked objVp) :vlax-null) ;; Lọc bỏ viewport tổng nếu cần
      (progn
        (setq center (vlax-safearray->list (vlax-variant-value (vla-get-Center objVp)))
              w (vla-get-Width objVp)
              h (vla-get-Height objVp))
        
        (cond
          ((= alignMode "TRÁI") (setq center (list (+ targetVal (/ w 2.0)) (cadr center) 0)))
          ((= alignMode "PHẢI") (setq center (list (- targetVal (/ w 2.0)) (cadr center) 0)))
          ((= alignMode "TRÊN") (setq center (list (car center) (- targetVal (/ h 2.0)) 0)))
          ((= alignMode "DƯỚI") (setq center (list (car center) (+ targetVal (/ h 2.0)) 0))))
        
        (vla-put-Center objVp (vlax-3d-point center))
      )
    )
    (setq i (1+ i))
  )

  (princ (strcat "\nĐã dóng hàng " (itoa (sslength ss)) " Viewport theo mép " alignMode " thành công!"))
  (princ)
)