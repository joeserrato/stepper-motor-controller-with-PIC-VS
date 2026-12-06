#include "mcc_generated_files/system/system.h"
#include <stdint.h>
#include <stdbool.h>

#define RX_BUF_SIZE 40
static char    rxBuf[RX_BUF_SIZE];
static uint8_t rxLen = 0;


static void uart_send_str(const char *s)
{
    while(*s)
    {
        while(!UART1.IsTxReady());
        UART1.Write((uint8_t)*s++);
    }
}

// __delay_ms/__delay_us need constants, so wait in chunks
static void delay_us_var(uint32_t us)
{
    while(us >= 1000) { __delay_ms(1);  us -= 1000; }
    while(us >= 10)   { __delay_us(10); us -= 10;   }
}

static void set_resolution(uint8_t r)
{
    switch(r)
    {
        case 1:  MS1_LAT = 0; MS2_LAT = 0; MS3_LAT = 0; break; // full
        case 2:  MS1_LAT = 1; MS2_LAT = 0; MS3_LAT = 0; break; // 1/2
        case 4:  MS1_LAT = 0; MS2_LAT = 1; MS3_LAT = 0; break; // 1/4
        case 8:  MS1_LAT = 1; MS2_LAT = 1; MS3_LAT = 0; break; // 1/8
        default: MS1_LAT = 1; MS2_LAT = 1; MS3_LAT = 1; break; // 1/16
    }
}

// parse "freq,duty,res,steps,dir,enable"
static bool parse_command(const char *s, uint32_t v[6])
{
    for(uint8_t i = 0; i < 6; i++)
    {
        if(*s < '0' || *s > '9') return false;
        uint32_t n = 0;
        while(*s >= '0' && *s <= '9') { n = n * 10 + (uint32_t)(*s - '0'); s++; }
        v[i] = n;
        if(i < 5)
        {
            if(*s != ',') return false;
            s++;
        }
    }
    return true;
}

static void move_steps(uint32_t steps, uint32_t freq, uint32_t duty)
{
    uint32_t period = 1000000UL / freq;          // µs per step
    uint32_t high   = (period * duty) / 100UL;   // STEP high time
    if(high < 2) high = 2;
    uint32_t low = (period > high) ? (period - high) : 2;
    if(low < 2) low = 2;

    for(uint32_t i = 0; i < steps; i++)
    {
        STEP_LAT = 1;
        delay_us_var(high);
        STEP_LAT = 0;
        delay_us_var(low);
    }
}

static void handle_command(const char *line)
{
    uint32_t v[6];   // freq, duty, res, steps, dir, enable

    if(!parse_command(line, v))                              { uart_send_str("ERR\r\n"); return; }
    if(v[0] < 1 || v[0] > 5000)                              { uart_send_str("ERR\r\n"); return; }
    if(v[1] < 1 || v[1] > 99)                                { uart_send_str("ERR\r\n"); return; }
    if(v[2]!=1 && v[2]!=2 && v[2]!=4 && v[2]!=8 && v[2]!=16) { uart_send_str("ERR\r\n"); return; }

    if(v[5] == 0)                 
    {
        ENABLE_LAT = 1;           
        uart_send_str("OFF\r\n");
        return;
    }

    set_resolution((uint8_t)v[2]);
    DIR_LAT    = v[4] ? 1 : 0;
    ENABLE_LAT = 0;               
    __delay_ms(5);                

    uart_send_str("OK\r\n");
    move_steps(v[3], v[0], v[1]);
    uart_send_str("DONE\r\n");
}

// ---------- main ----------
int main(void)
{
    SYSTEM_Initialize();
    INTERRUPT_GlobalInterruptEnable();   

    STEP_LAT   = 0;
    ENABLE_LAT = 1;                      
    set_resolution(1);
    DIR_LAT = 1;

    while(1)
    {
        if(UART1.IsRxReady())
        {
            char c = (char)UART1.Read();

            if(c == '\n' || c == '\r')
            {
                if(rxLen > 0)
                {
                    rxBuf[rxLen] = '\0';
                    handle_command(rxBuf);
                    rxLen = 0;
                }
            }
            else if(rxLen < RX_BUF_SIZE - 1)
            {
                rxBuf[rxLen++] = c;
            }
            else
            {
                rxLen = 0;               
            }
        }
    }
}