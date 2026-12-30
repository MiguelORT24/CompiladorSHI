; Asignacion de registros
; Valor | Tipo variable/temporal | Registros | Memoria
; a | variable | - | Si
; b | variable | - | Si
; k | variable | - | Si
; sin_uso | variable | - | Si
; t2 | temporal | AX | Si
; x | variable | BX | Si
; y | variable | - | Si
.MODEL SMALL
.386
.STACK 100h
.DATA
msg_res DB 'Resultado: $'
msg_div DB 'Error: division entre cero$'
in_buf DB 7, 0, 7 DUP(0)
v_a DW 0
v_b DW 0
v_k DW 0
v_sin_uso DW 0
v_x DW 0
v_y DW 0
msg_in_a DB 'Ingrese a: $'
msg_in_b DB 'Ingrese b: $'
t2 DW 0
.CODE
main PROC
    mov ax,@data
    mov ds,ax
; #1 (READ, , , a)
    mov dx,OFFSET msg_in_a
    call read_int
    mov [v_a],AX
; #2 (READ, , , b)
    mov dx,OFFSET msg_in_b
    call read_int
    mov [v_b],AX
; #5 (+, a, b, t2)
    mov ax,[v_a]
    add AX,[v_b]
; #6 (=, t2, , x)
    mov bx,AX
    mov [v_x],BX
; #10 (PRINT, t2, , )
    push ax
    call print_int
    pop ax
; #12 (PRINT, 10, , )
    push ax
    mov ax,10
    call print_int
    pop ax
; #13 (RETURN, t2, , )
    mov [t2],ax
    mov ax,[t2]
    call print_result
    jmp _U4_EXIT
_U4_EXIT:
    mov ax,4C00h
    int 21h
main ENDP
print_result PROC NEAR
    push ax
    push dx
    mov dx, OFFSET msg_res
    mov ah, 09h
    int 21h
    pop dx
    pop ax
    call print_int
    ret
print_result ENDP
print_int PROC NEAR
    push ax
    push bx
    push cx
    push dx
    push si
    mov si, ax
    cmp ax, 0
    jge PRINT_POSITIVE
    mov dl, '-'
    mov ah, 02h
    int 21h
    neg si
PRINT_POSITIVE:
    mov ax, si
    xor cx, cx
    mov bx, 10
PRINT_CONVERT:
    xor dx, dx
    div bx
    push dx
    inc cx
    cmp ax, 0
    jne PRINT_CONVERT
PRINT_DIGIT:
    pop dx
    add dl, '0'
    mov ah, 02h
    int 21h
    loop PRINT_DIGIT
    mov dl, 0Dh
    mov ah, 02h
    int 21h
    mov dl, 0Ah
    mov ah, 02h
    int 21h
    pop si
    pop dx
    pop cx
    pop bx
    pop ax
    ret
print_int ENDP
read_int PROC NEAR
    push bx
    push cx
    push dx
    push si
    push di
    mov ah, 09h
    int 21h
    mov dx, OFFSET in_buf
    mov ah, 0Ah
    int 21h
    mov dl, 0Dh
    mov ah, 02h
    int 21h
    mov dl, 0Ah
    mov ah, 02h
    int 21h
    xor ax, ax
    xor di, di
    mov si, OFFSET in_buf + 2
    mov cl, [in_buf + 1]
    xor ch, ch
    jcxz READ_END
READ_DIGIT:
    mov bl, [si]
    cmp bl, '-'
    jne READ_NOT_MINUS
    mov di, 1
    jmp READ_NEXT
READ_NOT_MINUS:
    cmp bl, '0'
    jb READ_NEXT
    cmp bl, '9'
    ja READ_NEXT
    sub bl, '0'
    xor bh, bh
    imul ax, ax, 10
    add ax, bx
READ_NEXT:
    inc si
    loop READ_DIGIT
    cmp di, 0
    je READ_END
    neg ax
READ_END:
    pop di
    pop si
    pop dx
    pop cx
    pop bx
    ret
read_int ENDP
DIV_CERO PROC NEAR
    mov dx, OFFSET msg_div
    mov ah, 09h
    int 21h
    mov ax, 4C01h
    int 21h
DIV_CERO ENDP
END main
