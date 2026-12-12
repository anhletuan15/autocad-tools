(defun c:LO ( / pt1 pt2 dx dy centerUcs scale paperWidth paperHeight 
               targetLayout layouts dcl_file dcl_id oldOsnap vp f
               doc acadObj p3 stdScaleVal)
  (vl-load-com)
  (setq acadObj (vlax-get-acad-object))
  (setq doc (vla-get-ActiveDocument acadObj))

  ;; 1. Chọn vùng Model
  (setq pt1 (getpoint "\nChọn góc thứ nhất: "))
  (if (not pt1) (exit))
  (setq pt2 (getcorner pt1 "\nChọn góc đối diện: "))
  (if (not pt2) (exit))

  (setq dx (abs (- (car pt2) (car pt1)))
        dy (abs (- (cadr pt2) (cadr pt1))))
  (setq centerUcs (list (/ (+ (car pt1) (car pt2)) 2.0)
                        (/ (+ (cadr pt1) (cadr pt2)) 2.0)
                        0.0))

  ;; 2. Nhập tỷ lệ
  (setq scale (getreal "\nMẫu số tỷ lệ (vd: 50 cho 1:50) <100>: "))
  (if (not scale) (setq scale 100.0))
  (setq paperWidth  (/ dx scale)
        paperHeight (/ dy scale))

  ;; 3. Map sang StandardScale enum (AcViewportScale)
  (setq stdScaleVal
    (cond
      ((= scale 1)     1)   ; 1:1
      ((= scale 2)     2)   ; 1:2
      ((= scale 4)     3)   ; 1:4
      ((= scale 5)     4)   ; 1:5
      ((= scale 8)     5)   ; 1:8
      ((= scale 10)    6)   ; 1:10
      ((= scale 16)    7)   ; 1:16
      ((= scale 20)    8)   ; 1:20
      ((= scale 30)    9)   ; 1:30
      ((= scale 40)   10)   ; 1:40
      ((= scale 50)   11)   ; 1:50
      ((= scale 100)  12)   ; 1:100
      (t               0)   ; Custom (fallback)
    )
  )

  ;; 4. Chọn Layout
  (setq layouts (layoutlist))
  (setq dcl_file (vl-filename-mktemp "LayoutSel.dcl"))
  (setq f (open dcl_file "w"))
  (write-line
    "LayoutSel : dialog { label = \"Chọn Layout đích\";
       : list_box { key = \"lst\"; width = 30; height = 10; }
       ok_cancel; }" f)
  (close f)
  (setq dcl_id (load_dialog dcl_file))
  (new_dialog "LayoutSel" dcl_id)
  (start_list "lst") (mapcar 'add_list layouts) (end_list)
  (setq targetLayout nil)
  (action_tile "lst" "(setq targetLayout (nth (atoi $value) layouts))")

  (if (and (= (start_dialog) 1) targetLayout)
    (progn
      (setvar "CTAB" targetLayout)
      (setq p3 (getpoint "\nClick điểm đặt tâm khung nhìn: "))
      (setq oldOsnap (getvar "OSMODE"))
      (setvar "OSMODE" 0)

      ;; 5. Tạo Viewport
      (command "_.MVIEW"
               (list (- (car p3) (/ paperWidth 2.0))
                     (- (cadr p3) (/ paperHeight 2.0)))
               (list (+ (car p3) (/ paperWidth 2.0))
                     (+ (cadr p3) (/ paperHeight 2.0))))
      (setq vp (vlax-ename->vla-object (entlast)))

      ;; 6. Gán tỷ lệ qua API (KHÔNG dùng ZOOM xp để tránh bị override)
      (if (> stdScaleVal 0)
        (vla-put-StandardScale vp stdScaleVal)      ; → Standard scale = 1:xx
        (vla-put-CustomScale   vp (/ 1.0 scale))   ; fallback tỷ lệ lạ
      )

      ;; 7. Căn tâm viewport vào vùng chọn (dùng API, không ZOOM)
      (vla-put-ViewCenter vp
        (vlax-2d-point (car centerUcs) (cadr centerUcs)))

      ;; 8. Khoá Viewport
      (vla-put-DisplayLocked vp :vlax-true)

      (setvar "OSMODE" oldOsnap)
      (princ (strcat "\nĐã tạo Viewport 1:"
                     (rtos scale 2 0)
                     (if (> stdScaleVal 0)
                       " — Standard scale OK."
                       " — Custom scale (tỷ lệ không chuẩn).")))
    )
  )

  (unload_dialog dcl_id)
  (vl-file-delete dcl_file)
  (princ)
)