# Stepper Motor Controller with PIC16F13145 and Visual Studio

A Windows Forms app (Visual Studio 2022, VB.NET) that controls a stepper motor through a PIC16F13145 and an A4988 driver. The PC sends the frequency, duty cycle, resolution, angle, and direction over a serial (UART) link. The PIC generates the STEP pulses and sets the A4988 pins.

## Features

- Set the step frequency (Hz) and duty cycle (%)
- Select the resolution: Full, Half, Quarter, Eighth, or Sixteenth step
- Enter the rotation angle in degrees
- Choose the direction (Clockwise / Counter Clockwise, or Forward / Backward)
- Enable or disable the A4988 driver from the PC

## Repository structure

```
STEPPER MOTOR/
├── README.md
├── <MPLAB X project folder>.X     PIC16F13145 firmware (MCC generated + main.c)
└── <Visual Studio project folder> Windows Forms app (Form1.vb)
```

Rename the folders above to match your actual project folders.

---

## 1. Hardware needed

| Qty | Part | Notes |
|---|---|---|
| 1 | PIC16F13145 (QFN20 or Curiosity Nano board) | Microcontroller |
| 1 | A4988 stepper driver module | Pololu-style board |
| 1 | Bipolar stepper motor (4 wires) | Example: NEMA 17, 1.8° (200 steps/rev) |
| 1 | 12 V DC power supply | Motor supply (VMOT). Must supply the motor's rated current |
| 1 | 5 V DC power supply | A4988 logic supply (VDD) |
| 1 | USB-to-TTL serial adapter (CP2102, CH340, or FTDI) | Creates the COM port (COM5 in this project) |
| 1 | Power source for the PIC | Laptop via the adapter, or a power bank (use only one) |
| 1 | Programmer / debugger (PICkit or Curiosity Nano) | To program the PIC from MPLAB X |
| 1 | 100 µF electrolytic capacitor (recommended) | Across VMOT and GND on the A4988 |
| 1 | Breadboard and jumper wires | |
| 1 | Multimeter | To find the motor coil pairs and set Vref |
| 1 | Small screwdriver | For the A4988 current-limit potentiometer |

### Software

- MPLAB X IDE v6.25 with the XC8 compiler and MPLAB Code Configurator (MCC)
- Visual Studio 2022 with the .NET desktop development workload
- Git

---

## 2. Pin assignment (PIC16F13145)

| PIC pin | Package pin (QFN20) | Custom name | Direction | Connects to |
|---|---|---|---|---|
| RC0 | 13 | MS1 | Output | A4988 MS1 |
| RC1 | 12 | MS2 | Output | A4988 MS2 |
| RC2 | 11 | MS3 | Output | A4988 MS3 |
| RC3 | 4 | DIR | Output | A4988 DIR |
| RC6 | 5 | ENABLE | Output | A4988 ENABLE (active LOW) |
| RC7 | 6 | STEP | Output | A4988 STEP |
| RC5 | 2 | RX (EUSART1 RX1) | Input | USB-TTL adapter **TX** |
| RC4 | 3 | TX (EUSART1 TX1) | Output | USB-TTL adapter **RX** |
| VDD | 18 | | Power | PIC supply |
| VSS | 17 | | Ground | Common ground |

If you use a Curiosity Nano board, the pin numbers on the board differ from the bare QFN20 chip. Match them to the pin names (RC0, RC1, and so on).

---

## 3. Wiring (step by step)

### 3.1 PIC16F13145 to A4988 (control signals)

| PIC pin | A4988 pin | Purpose |
|---|---|---|
| RC0 | MS1 | Resolution select |
| RC1 | MS2 | Resolution select |
| RC2 | MS3 | Resolution select |
| RC3 | DIR | Direction |
| RC6 | ENABLE | Driver on/off (LOW = on) |
| RC7 | STEP | One pulse = one step |
| | RESET to SLEEP | Connect these two pins together with a jumper wire |

### 3.2 PIC16F13145 to USB-TTL adapter (UART, 9600 baud, 8N1)

| PIC pin | Adapter pin |
|---|---|
| RC5 (RX) | TX |
| RC4 (TX) | RX |
| GND | GND |

TX and RX are **crossed**. If the PIC is powered by a power bank, leave the adapter's 5V/3.3V pin **unconnected**. If you power the PIC from the adapter instead, remove the power bank.

### 3.3 A4988 to stepper motor

| A4988 pin | Motor wire |
|---|---|
| 1A | Coil 1, wire A |
| 1B | Coil 1, wire B |
| 2A | Coil 2, wire A |
| 2B | Coil 2, wire B |

Find the coil pairs with a multimeter: two wires of the same coil read a few ohms, and wires from different coils read open. The motor has no ground wire.

### 3.4 Power connections

| Source | Connects to |
|---|---|
| 12 V supply (+) | A4988 **VMOT** |
| 12 V supply (-) | A4988 **GND** (next to VMOT) |
| 100 µF capacitor (+ leg) | A4988 VMOT |
| 100 µF capacitor (- leg) | A4988 GND (next to VMOT) |
| 5 V supply (+) | A4988 **VDD** |
| 5 V supply (-) | A4988 **GND** (next to VDD) |
| PIC supply (+) | PIC VDD (pin 18) |
| PIC supply (-) | PIC VSS (pin 17) |

### 3.5 Common ground (required)

Join all of these grounds together:

- 12 V supply (-)
- 5 V supply (-)
- Both A4988 GND pins
- PIC VSS
- USB-TTL adapter GND
- Power bank (-), if used

Never connect the 12 V positive to the 5 V positive.

### 3.6 Block diagram

```
 Laptop (VS 2022)
       │ USB
 USB-TTL adapter ──TX/RX──► PIC16F13145 ──MS1,MS2,MS3,DIR,ENABLE,STEP──► A4988 ──1A,1B,2A,2B──► Stepper motor
                               ▲                                          ▲   ▲
                          PIC supply                               12 V (VMOT)  5 V (VDD)

 All grounds (12 V, 5 V, A4988, PIC, adapter) are joined at one common ground.
```

---

## 4. A4988 current limit (Vref)

Set Vref before running the motor, with the A4988 powered and the motor connected:

- Boards with 0.068 Ω sense resistors: **Vref = motor rated current × 0.544**
- Boards with 0.1 Ω sense resistors: **Vref = motor rated current × 0.8**

Measure between the potentiometer screw and GND, and turn the potentiometer slowly. Do not exceed the motor's rated current.

---

## 5. Resolution table

| Resolution | MS1 (RC0) | MS2 (RC1) | MS3 (RC2) | Steps per revolution |
|---|---|---|---|---|
| Full Step | 0 | 0 | 0 | 200 |
| Half Step | 1 | 0 | 0 | 400 |
| Quarter | 0 | 1 | 0 | 800 |
| Eighth | 1 | 1 | 0 | 1600 |
| Sixteenth | 1 | 1 | 1 | 3200 |

Steps sent to the PIC = `degree / 360 × steps per revolution`. Example: 90° at Half Step = 100 steps.

---

## 6. Serial protocol (PC to PIC)

The PC sends one text line ending with a newline (`\n`):

```
frequency,duty,resolution,steps,direction,enable
```

| Field | Range | Meaning |
|---|---|---|
| frequency | 1 to 5000 | Step rate in Hz |
| duty | 1 to 99 | STEP high time, in % of the period |
| resolution | 1, 2, 4, 8, 16 | Microstep divisor |
| steps | 0 and up | Number of steps to move |
| direction | 1 or 0 | 1 = Clockwise / Forward, 0 = Counter Clockwise / Backward |
| enable | 1 or 0 | 1 = move, 0 = disable the driver |

Example: `200,50,1,50,1,1` means 200 Hz, 50% duty, full step, 50 steps (90°), clockwise, enabled.

The PIC replies with `OK`, `DONE`, `OFF`, or `ERR`.

---

## 7. PIC firmware setup (MPLAB X)

1. Open the MPLAB X project and open the **MCC** tab.
2. In **Pin Manager**, set RC0 to RC3, RC6, and RC7 as GPIO outputs with the names MS1, MS2, MS3, DIR, ENABLE, STEP. Set RC5 = RX1 and RC4 = TX1 (EUSART1).
3. In the **UART1** tab, set 9600 baud, 8 data bits, no parity, 1 stop bit, with transmit and receive enabled.
4. Check that the **Clock Control** setting matches the real oscillator.
5. Click **Generate**, then **Clean and Build**, then program the PIC.

## 8. Windows app setup (Visual Studio 2022)

1. Open the Visual Studio project.
2. Set the COM port in `Form1_Load` (`.PortName = "COM5"`) to your adapter's port. Find it in Device Manager under Ports (COM & LPT).
3. Build and run.
4. Radio buttons for the resolution and the direction must be in separate Panels or GroupBoxes, so each group works on its own.

### Form controls

| Control | Function |
|---|---|
| TextBox1 | Frequency (Hz) |
| TextBox2 | Duty cycle (%) |
| TextBox3 | Degree of rotation |
| RadioButton1 to 5 | Full, Half, Quarter, Eighth, Sixteenth step |
| RadioButton6 / 7 | Direction |
| CheckBox1 (or Btn1) | Enable: sends the move command |
| SerialPort1 | UART link to the PIC (9600, 8N1) |

---

## 9. How to use

1. Wire everything as in section 3 and set Vref (section 4).
2. Turn on the 12 V and 5 V supplies, then connect the PIC power and the USB adapter.
3. Run the Windows app and confirm that the COM port opens.
4. Start with a test move: frequency **200**, duty **50**, **Full Step**, degree **90**, then enable. The motor should turn a quarter turn.
5. Before unplugging anything, disable the driver and turn off the 12 V supply.

---

## 10. Troubleshooting

| Problem | Likely cause and fix |
|---|---|
| Motor does not move | Jumper RESET to SLEEP, check the common ground, and check that ENABLE is LOW |
| Motor shakes or ticks without turning | Coil pairs are mixed up (1A/1B must be one coil), Vref is too low, or the speed is too high |
| Motor is weak or stalls at high speed | Lower the frequency, raise Vref slightly, or use a higher motor voltage |
| No response from the PIC | Swap the TX and RX wires, check the COM port and the 9600 baud setting, and check the common ground |
| Wrong rotation direction | Swap the direction values in the app, or reverse one coil's wires |
| PIC logic seems unreliable | A 3.3 V PIC output is marginal for an A4988 running at 5 V. Run the PIC at 5 V, or power the A4988 VDD from 3.3 V |

## 11. Safety notes

- Never connect or disconnect the motor while the 12 V supply is on. This can destroy the A4988.
- Do not power the PIC from two sources at the same time (for example, a power bank and the adapter's power pin).
- The A4988 and the motor get hot. Do not touch them right after a long run.

## Author

Your Name  
Embedded Systems, 4th Year 1st Semester
