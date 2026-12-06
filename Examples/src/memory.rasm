.text
                _start:
            
                    lui r9, my_byte
                    addi r9, r9, my_byte
                    lb a0, 0(r9)
                    lh a1, 1(r9)
                    lw a2, 3(r9)

                    lui r8, my_dest1
                    addi r8, r8, my_dest1
                    sw a2, 0(r8)


                    lui r9, my_test
                    addi r9, r9, my_test
                    lb a0, 0(r9)
                    lh a1, 0(r9)
                    lw a2, 0(r9)

                    lui r8, my_dest2
                    addi r8, r8, my_dest2
                    sw a2, 0(r8)

                    ecall
                .data
                    my_byte:
                        .byte 0x1B
                    my_half:
                        .half 0x1B2B # 2 bytes
                    my_word:
                        .word 0x1B2B3B4B # 4 bytes
                    .align 4 # align 2^4 = 16 bytes
                    my_test:
                        .byte 0x1C, 0x2C, 0x3C, 0x4C
                    my_dest1: .space 4
                    my_dest2: .space 4